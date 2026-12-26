package ge.glgoffice.invoices;

import ge.glgoffice.invoices.Library.Node;
import java.io.*;
import java.math.BigDecimal;
import java.util.*;
import java.util.zip.*;

final class Inventory {
    private static final class Row {
        String name,unit; BigDecimal available;
    }
    private final Map<String,List<Row>> rows=new HashMap<>();
    int size(){int n=0;for(List<Row> list:rows.values())n+=list.size();return n;}
    private static int column(String address){
        int n=0;
        for(char c:address.toCharArray()){if(c<'A'||c>'Z')break;n=26*n+c-'A'+1;}
        return n;
    }
    private static String key(String value){return value.trim().toUpperCase(Locale.ROOT);}
    private static String words(Node n){
        if("t".equals(n.key))return n.text;
        StringBuilder sb=new StringBuilder();
        for(Node part:n.children)sb.append(words(part));
        return sb.toString();
    }
    private static String cell(Node n,List<String> strings){
        if(n==null||"e".equals(n.attr("t")))return "";
        String s=n.get("v");
        if("inlineStr".equals(n.attr("t")))s=words(n);
        if("s".equals(n.attr("t")))s=strings.get(Integer.parseInt(s));
        return s.trim();
    }
    static Inventory read(Reader reader,InputStream input)throws Exception{
        Map<String,byte[]> xml=new HashMap<>();
        int total=0;
        try(ZipInputStream zip=new ZipInputStream(input)){
            ZipEntry e;
            while((e=zip.getNextEntry())!=null){
                byte[] bytes=reader.bytes(zip,16*Reader.MB);
                if((total+=bytes.length)>48*Reader.MB)throw new IOException("XLSX limit");
                if(e.getName().startsWith("xl/"))xml.put(e.getName(),bytes);
            }
        }
        List<String> strings=new ArrayList<>();
        if(xml.containsKey("xl/sharedStrings.xml"))
            for(Node s:Library.parse(xml.get("xl/sharedStrings.xml")).all("si"))strings.add(words(s));
        Inventory warehouse=new Inventory(),products=new Inventory();
        for(String path:xml.keySet()){
            if(!path.matches("xl/worksheets/_rels/[^/]+[.]xml[.]rels"))continue;
            Node sheet=null;
            for(Node rel:Library.parse(xml.get(path)).all("Relationship")){
                if(!rel.attr("Type").endsWith("/table"))continue;
                String target=rel.attr("Target").replaceFirst("^(/|[.][.]/)","");
                if(!target.startsWith("xl/"))target="xl/"+target;
                Node table=Library.parse(xml.get(target));
                String name=table.attr("displayName");
                if(!name.matches("(?i)(Imported|Berdia|Domestic)(_Inactive)?|SpareParts|Products"))continue;
                Inventory data=name.equalsIgnoreCase("Products")?products:warehouse;
                String[] range=table.attr("ref").split(":");
                int first=Integer.parseInt(range[0].replaceAll("[A-Z]",""));
                int last=Integer.parseInt(range[1].replaceAll("[A-Z]",""))-("1".equals(table.attr("totalsRowCount"))?1:0);
                int code=-1,label=-1,unit=-1,qty=-1,c=column(range[0]);
                for(Node col:table.node("tableColumns").all("tableColumn")){
                    switch(col.attr("name").trim()){
                        case "არტიკული":code=c;break;
                        case "დასახელება":label=c;break;
                        case "ერთეული":case "ზომის ერთეული":unit=c;break;
                        case "ნაშთი":case "ნაშთი საწყობში":case "რაოდენობა":case "ხელმისაწვდომი რაოდენობა":
                        case "მიმდინარე ნაშთი":case "Stock":case "Available":if(qty<0)qty=c;break;
                    }
                    c++;
                }
                if(sheet==null)sheet=Library.parse(xml.get(path.replace("_rels/","").replace(".rels",""))).node("sheetData");
                for(Node row:sheet.all("row")){
                    reader.check();
                    int index=Integer.parseInt(row.attr("r"));
                    if(index<=first||index>last)continue;
                    Map<Integer,Node> cells=new HashMap<>();
                    for(Node x:row.all("c"))cells.put(column(x.attr("r")),x);
                    String sku=cell(cells.get(code),strings);
                    if(sku.isEmpty()||sku.equals("ჯამი"))continue;
                    Row item=new Row();item.name=cell(cells.get(label),strings);item.unit=cell(cells.get(unit),strings);
                    try{item.available=new BigDecimal(cell(cells.get(qty),strings).replace(',','.'));}
                    catch(NumberFormatException ignored){}
                    data.rows.computeIfAbsent(key(sku),k->new ArrayList<>()).add(item);
                }
            }
        }
        if(warehouse.size()+products.size()==0)throw new IOException("XLSX • პროდუქცია ვერ მოიძებნა");
        return warehouse.size()>0?warehouse:products;
    }
    Map<Node,String> warnings(Node invoice){
        Map<Node,String> result=new HashMap<>();
        Map<Row,List<Node>> demand=new HashMap<>();
        for(Node item:invoice.node("Items").all("Item")){
            List<Row> list=rows.get(key(item.get("Article")));
            if(list==null)continue;
            List<Row> matches=new ArrayList<>(list);
            if(list.size()>1)matches.removeIf(r->!r.name.equalsIgnoreCase(item.get("Name"))||!r.unit.equalsIgnoreCase(item.get("Unit")));
            if(matches.size()!=1){result.put(item,"რამდენიმე ვარიანტი • ნაშთი უცნობია");continue;}
            demand.computeIfAbsent(matches.get(0),k->new ArrayList<>()).add(item);
        }
        for(Row row:demand.keySet()){
            BigDecimal needed=BigDecimal.ZERO;
            for(Node item:demand.get(row))needed=needed.add(new BigDecimal(item.get("Quantity")));
            if(row.available==null||row.available.compareTo(needed)<0)
                for(Node item:demand.get(row))result.put(item,row.available==null?"ნაშთი უცნობია":"ნაშთი "+row.available+" • მოთხოვნილია "+needed);
        }
        return result;
    }
}
