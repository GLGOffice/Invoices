package ge.glgoffice.invoices;

import android.app.Activity;
import android.app.DatePickerDialog;
import android.content.Intent;
import android.os.Bundle;
import android.text.*;
import android.util.Xml;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.math.*;
import java.time.LocalDate;
import java.time.format.DateTimeFormatter;
import java.util.*;
import org.xmlpull.v1.XmlSerializer;

public final class MainActivity extends Activity {
    private final List<Line> lines = new ArrayList<>();
    private final List<EditText> header = new ArrayList<>();
    private LinearLayout products;
    private TextView total;
    private Button date;
    private LocalDate day = LocalDate.now();
    private String pending;
    private static final String NS = "urn:glgoffice:invoices:v1";

    private int dp(int value) { return Math.round(value * getResources().getDisplayMetrics().density); }
    private LinearLayout stack(ViewGroup parent, boolean horizontal) {
        LinearLayout box = new LinearLayout(this);
        box.setOrientation(horizontal ? LinearLayout.HORIZONTAL : LinearLayout.VERTICAL);
        parent.addView(box, -1, -2);
        return box;
    }
    private TextView title(ViewGroup parent, String text) {
        TextView t = new TextView(this);
        t.setText(text);
        t.setTextSize(16);
        t.setTextColor(0xffffffff);
        t.setBackgroundColor(0xff18334c);
        t.setPadding(dp(12), dp(9), dp(12), dp(9));
        parent.addView(t, -1, -2);
        return t;
    }
    private Button button(ViewGroup parent, String text, View.OnClickListener action) {
        Button b = new Button(this);
        b.setText(text);
        b.setOnClickListener(action);
        parent.addView(b);
        return b;
    }
    private EditText field(LinearLayout parent, String hint) {
        EditText e = new EditText(this);
        e.setHint(hint);
        e.setSingleLine();
        e.setMinHeight(dp(48));
        e.setTextSize(15);
        if (parent.getOrientation() == LinearLayout.HORIZONTAL)
            parent.addView(e, new LinearLayout.LayoutParams(0,-2,1));
        else parent.addView(e, -1, -2);
        return e;
    }
    private void pair(LinearLayout parent, String first, String second) {
        LinearLayout row = stack(parent,true);
        header.add(field(row,first));
        header.add(field(row,second));
    }
    private void showDate() { date.setText(day.format(DateTimeFormatter.ofPattern("dd.MM.uuuu"))); }

    @Override public void onCreate(Bundle saved) {
        super.onCreate(saved);
        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        setContentView(root);
        root.setOnApplyWindowInsetsListener((view, insets) -> {
            view.setPadding(0,insets.getSystemWindowInsetTop(),0,insets.getSystemWindowInsetBottom());
            return insets;
        });
        title(root,"GLG   /   ინვოისი");
        ScrollView scroll = new ScrollView(this);
        root.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
        LinearLayout body = stack(scroll,false);
        body.setPadding(dp(10),dp(6),dp(10),dp(10));
        LinearLayout row = stack(body,true);
        header.add(field(row,"ნომერი"));
        date = button(row,"",v -> new DatePickerDialog(this,(dialog,y,m,d) -> {
            day=LocalDate.of(y,m+1,d);
            showDate();
        },day.getYear(),day.getMonthValue()-1,day.getDayOfMonth()).show());
        pair(body,"გამყიდველი","ს/კ");
        pair(body,"კლიენტი","ს/კ");
        title(body,"პროდუქცია");
        products = stack(body,false);
        button(body,"＋ პროდუქტი",v -> add(null));
        title(body,"საბანკო რეკვიზიტები");
        pair(body,"ბანკი","ბანკის კოდი");
        header.add(field(body,"ანგარიში"));
        header.add(field(body,"შენიშვნა"));
        total = title(root,"");
        button(root,"XML • შენახვა",v -> export()).getLayoutParams().width=-1;
        if (saved == null) add(null);
        else {
            day=LocalDate.parse(saved.getString("day"));
            pending=saved.getString("pending");
            for (int i=0;i<header.size();i++) header.get(i).setText(saved.getString("h"+i));
            for (int i=0;i<saved.getInt("count");i++) add(saved.getStringArray("line"+i));
        }
        showDate();
        calculate();
    }
    @Override protected void onSaveInstanceState(Bundle out) {
        super.onSaveInstanceState(out);
        out.putString("day",day.toString());
        out.putString("pending",pending);
        for(int i=0;i<header.size();i++) out.putString("h"+i,text(header.get(i)));
        out.putInt("count",lines.size());
        for(int i=0;i<lines.size();i++) out.putStringArray("line"+i,lines.get(i).values());
    }

    private static String text(EditText e) { return e.getText().toString().trim(); }
    private final class Line {
        final LinearLayout box = stack(products,false);
        final LinearLayout product = stack(box,true);
        final EditText code = field(product,"არტიკული"), name = field(product,"დასახელება");
        final LinearLayout amounts = stack(box,true);
        final EditText unit = field(amounts,"ერთეული"), qty = field(amounts,"რაოდ."), price = field(amounts,"ფასი ₾");
        String[] values() { return new String[]{text(code),text(name),text(unit),text(qty),text(price)}; }
        Line(String[] values) {
            button(product,"×",v -> { products.removeView(box); lines.remove(this); calculate(); })
                .setContentDescription("წაშლა");
            EditText[] inputs={code,name,unit,qty,price};
            if(values==null) qty.setText("1");
            else for(int i=0;i<inputs.length;i++) inputs[i].setText(values[i]);
            for(EditText f:new EditText[]{qty,price}) {
                f.setInputType(InputType.TYPE_CLASS_NUMBER | InputType.TYPE_NUMBER_FLAG_DECIMAL);
                f.addTextChangedListener(new TextWatcher() {
                    public void beforeTextChanged(CharSequence s,int a,int b,int c){}
                    public void onTextChanged(CharSequence s,int a,int b,int c){}
                    public void afterTextChanged(Editable s){ calculate(); }
                });
            }
        }
    }
    private void add(String[] values) { lines.add(new Line(values)); calculate(); }
    private BigDecimal number(EditText input, boolean price) {
        String s=text(input).replace(',','.');
        if(s.matches("[0-9]{1,12}([.][0-9]{1,"+(price?2:6)+"})?")) {
            BigDecimal n=new BigDecimal(s);
            if(price || n.signum()>0) return n;
        }
        throw new IllegalArgumentException(price?"შეამოწმეთ ფასი":"შეამოწმეთ რაოდენობა");
    }
    private void calculate() {
        BigDecimal amount=BigDecimal.ZERO;
        try {
            for(Line l:lines) amount=amount.add(number(l.qty,false).multiply(number(l.price,true)));
            total.setText("ჯამი    "+amount.setScale(2,RoundingMode.HALF_EVEN).toPlainString()+" ₾");
        } catch(IllegalArgumentException ex) { total.setText("ჯამი    —"); }
    }
    private void tag(XmlSerializer x,String key,EditText input,boolean required) throws IOException {
        String s=text(input);
        if(!s.isEmpty()) x.startTag(NS,key).text(s).endTag(NS,key);
        else if(required) {
            input.requestFocus();
            throw new IllegalArgumentException("შეავსეთ • "+input.getHint());
        }
    }
    private String invoice() throws IOException {
        if(lines.isEmpty()) throw new IllegalArgumentException("დაამატეთ პროდუქტი");
        StringWriter out=new StringWriter();
        XmlSerializer x=Xml.newSerializer();
        x.setOutput(out);
        x.startDocument("UTF-8",true);
        x.setPrefix("",NS);
        x.startTag(NS,"Invoice");
        x.startTag(NS,"Date").text(day.toString()).endTag(NS,"Date");
        tag(x,"Number",header.get(0),true);
        int i=1;
        for(String key:new String[]{"Supplier","Client"}) {
            x.startTag(NS,key);
            tag(x,"Name",header.get(i++),true);
            tag(x,"TaxId",header.get(i++),false);
            x.endTag(NS,key);
        }
        x.startTag(NS,"Items");
        for(Line l:lines) {
            x.startTag(NS,"Item");
            tag(x,"Article",l.code,false);
            tag(x,"Name",l.name,true);
            tag(x,"Unit",l.unit,false);
            x.startTag(NS,"Quantity").text(number(l.qty,false).toPlainString()).endTag(NS,"Quantity");
            x.startTag(NS,"UnitPrice").text(number(l.price,true).toPlainString()).endTag(NS,"UnitPrice");
            x.endTag(NS,"Item");
        }
        x.endTag(NS,"Items");
        x.startTag(NS,"BankDetails");
        for(String key:new String[]{"Bank","BankCode","Account"}) tag(x,key,header.get(i++),true);
        x.endTag(NS,"BankDetails");
        tag(x,"Note",header.get(i),false);
        x.endTag(NS,"Invoice");
        x.endDocument();
        return out.toString();
    }
    private void toast(String text){Toast.makeText(this,text,Toast.LENGTH_LONG).show();}
    private void export() {
        try {
            pending=invoice();
            startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
                .setType("application/xml").putExtra(Intent.EXTRA_TITLE,"Invoice-"+text(header.get(0)).replaceAll("[^a-zA-Z0-9-]","_")+".xml"),1);
        } catch(Exception e){ toast(e.getMessage()); }
    }
    @Override protected void onActivityResult(int code,int result,Intent data) {
        super.onActivityResult(code,result,data);
        if(code!=1||result!=RESULT_OK||data==null||data.getData()==null||pending==null)return;
        try {
            try(OutputStream output=getContentResolver().openOutputStream(data.getData(),"wt")){
                if(output==null)throw new IOException("XML");
                output.write(pending.getBytes("UTF-8"));
            }
            toast("შენახულია");
        } catch(Exception e){ toast(e.getMessage()); }
        finally { pending=null; }
    }
}
