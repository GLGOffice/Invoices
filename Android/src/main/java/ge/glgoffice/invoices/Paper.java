package ge.glgoffice.invoices;

import android.text.TextUtils;
import ge.glgoffice.invoices.Library.Node;

final class Paper {
    static String safe(String value){return TextUtils.htmlEncode(value);}
    static String fields(Node n,String... keys){
        StringBuilder s=new StringBuilder();
        for(String k:keys)if(!n.get(k).isEmpty())s.append(safe(n.get(k))).append("<br>");
        return s.toString();
    }
    static String render(Node bill,boolean compact){
        String ink=compact?"#18344e":"#000";
        StringBuilder html=new StringBuilder("<!doctype html><meta charset=utf-8><style>body{font:14px sans-serif;overflow-wrap:anywhere}th{background:"+ink+";color:white}td,th{padding:5px;border:1px solid #aaa}table{border-collapse:collapse;width:100%}tr{break-inside:avoid}section{margin:16px 0}h1{float:right;font-size:18px}h2{border-bottom:3px solid "+ink+"}</style>");
        html.append("<h1>INVOICE № ").append(safe(bill.get("Number"))).append("<br>").append(safe(bill.get("Date"))).append("</h1>");
        html.append("<h2>").append(safe(bill.node("Supplier").get("TradeName"))).append("</h2>");
        if(compact)html.append("<div style='display:flex;gap:40px'>");
        for(String p:new String[]{"Supplier","Client"})html.append("<section><b>").append(p.equals("Client")?"კლიენტი":"გამყიდველი")
            .append("</b><br>").append(fields(bill.node(p),"Name","TaxId","City","Address","Phone")).append("</section>");
        if(compact)html.append("</div>");
        html.append("<table><thead><tr><th>არტიკული<th>დასახელება<th>ერთეული<th>რაოდენობა<th>ფასი<th>თანხა</tr></thead>");
        for(Node row:bill.node("Items").all("Item")){
            html.append("<tr>");
            for(String key:new String[]{"Article","Name","Unit","Quantity","UnitPrice"})html.append("<td>").append(safe(row.get(key))).append("</td>");
            html.append("<td>").append(Library.money(row.amount())).append("</td></tr>");
        }
        return html.append("<tr><th colspan=5>ჯამი დღგ-ს ჩათვლით<th>").append(Library.money(bill.amount()))
            .append("</tr></table><h3>საბანკო რეკვიზიტები</h3>").append(fields(bill.node("BankDetails"),"Bank","BankCode","Account"))
            .append("<p>").append(safe(bill.get("Note"))).append("</p>").toString();
    }
}
