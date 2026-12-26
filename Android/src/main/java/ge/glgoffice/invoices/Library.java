package ge.glgoffice.invoices;

import android.util.Xml;
import org.xmlpull.v1.XmlPullParser;
import java.io.*;
import java.math.*;
import java.time.LocalDate;
import java.util.*;

final class Library {
    static final String NS="urn:glgoffice:";
    static final class Node {
        String key, ns, text="";
        final List<Node> children=new ArrayList<>();
        final Map<String,String> attributes=new HashMap<>();
        String attr(String name){ return attributes.getOrDefault(name,""); }
        Node node(String name){
            for(Node n:children) if(name.equals(n.key)) return n;
            return new Node();
        }
        String get(String name){return node(name).text;}
        List<Node> all(String name){
            List<Node> list=new ArrayList<>();
            for(Node n:children) if(name.equals(n.key))list.add(n);
            return list;
        }
        BigDecimal amount(){
            if("Item".equals(key)) return new BigDecimal(get("Quantity")).multiply(new BigDecimal(get("UnitPrice")));
            BigDecimal total=BigDecimal.ZERO;
            for(Node n:node("Items").all("Item")) total=total.add(n.amount());
            return total;
        }
    }
    static Node parse(byte[] data) throws Exception {
        XmlPullParser xml=Xml.newPullParser();
        xml.setFeature(XmlPullParser.FEATURE_PROCESS_NAMESPACES,true);
        xml.setFeature(XmlPullParser.FEATURE_PROCESS_DOCDECL,false);
        xml.setInput(new ByteArrayInputStream(data),null);
        Deque<Node> stack=new ArrayDeque<>();
        Node root=null;
        int count=0;
        for(int event=xml.nextToken();event!=XmlPullParser.END_DOCUMENT;event=xml.nextToken()){
            if(event==XmlPullParser.DOCDECL) throw new IOException("DTD");
            if(event==XmlPullParser.START_TAG){
                if(stack.size()>32||++count>150000)throw new IOException("XML limit");
                Node n=new Node();
                n.key=xml.getName(); n.ns=xml.getNamespace();
                for(int j=0;j<xml.getAttributeCount();j++)n.attributes.put(xml.getAttributeName(j),xml.getAttributeValue(j));
                if(stack.isEmpty())root=n;
                else stack.peek().children.add(n);
                stack.push(n);
            } else if(event==XmlPullParser.END_TAG)stack.pop();
            else if(!stack.isEmpty()&&(event==XmlPullParser.TEXT||event==XmlPullParser.CDSECT||event==XmlPullParser.ENTITY_REF)){
                Node n=stack.peek();
                if(xml.getText()==null||n.text.length()+xml.getText().length()>100000)throw new IOException("XML text");
                n.text+=xml.getText();
            }
        }
        if(root==null)throw new IOException("XML");
        return root;
    }
    final List<Node> invoices=new ArrayList<>(),clients=new ArrayList<>(),prices=new ArrayList<>();
    private final Set<String> sidecars=new HashSet<>();
    void add(byte[] bytes) throws Exception {
        Node n=parse(bytes);
        if("Invoice".equals(n.key)&&n.ns.equals(NS+"invoices:v1")){
            LocalDate.parse(n.get("Date"));
            if(n.get("Number").trim().isEmpty()||n.node("Client").get("Name").trim().isEmpty()||
                    n.node("Supplier").get("Name").trim().isEmpty()||n.node("Items").all("Item").isEmpty()) throw new IOException("Invoice");
            for(Node item:n.node("Items").all("Item")){
                BigDecimal q=decimal(item.get("Quantity")),p=decimal(item.get("UnitPrice"));
                if(q.signum()<=0||p.signum()<0||p.stripTrailingZeros().scale()>2||item.get("Name").isEmpty())throw new IOException("Item");
            }
            invoices.add(n);
        } else if("Clients".equals(n.key)&&n.ns.equals(NS+"clients:v1")&&sidecars.add(n.key)){
            clients.addAll(n.all("Client"));
        } else if("Prices".equals(n.key)&&(n.ns.equals(NS+"invoices:prices:v1")||n.ns.equals(NS+"clients:prices:v1"))&&sidecars.add(n.key)){
            for(Node p:n.all("Price")){
                if(!"GEL".equals(p.attr("currency"))||decimal(p.attr("amount")).signum()<0)throw new IOException("Price");
                prices.add(p);
            }
        } else throw new IOException("XML V1 • "+n.key);
    }
    static BigDecimal decimal(String raw)throws IOException{
        if(!raw.matches("[0-9]{1,29}([.][0-9]{1,28})?"))throw new IOException("Decimal");
        return new BigDecimal(raw);
    }
    void finish() throws IOException {
        Set<String> ids=new HashSet<>();
        for(Node c:clients)if(c.attr("id").isEmpty()||!ids.add(c.attr("id")))throw new IOException("Client ID");
        for(Node p:prices)if(!ids.contains(p.attr("clientId")))throw new IOException("Prices.xml • Clients.xml");
        invoices.sort((a,b)->b.get("Date").compareTo(a.get("Date")));
        clients.sort(Comparator.comparing(c->c.get("Name")));
    }
    static String money(BigDecimal n){return n.setScale(2,RoundingMode.HALF_EVEN).toPlainString()+" ₾";}
}
