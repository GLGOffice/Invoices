package ge.glgoffice.invoices;

import android.app.*;
import android.content.*;
import android.graphics.Typeface;
import android.net.Uri;
import android.os.Bundle;
import android.print.*;
import android.text.*;
import android.view.*;
import android.webkit.*;
import android.widget.*;
import com.google.android.gms.auth.api.identity.*;
import com.google.android.gms.common.api.Scope;
import java.io.*;
import java.nio.file.*;
import java.util.*;
import java.util.concurrent.*;
import java.util.function.Consumer;
import ge.glgoffice.invoices.Library.Node;
import static ge.glgoffice.invoices.Library.money;

public final class MainActivity extends Activity {
    private static final int INK=0xff18344e,ACCENT=0xff075998,SLATE=0xff435871,LIGHT=0xffe5eff7;
    private static final int OPEN=10,AUTH=11,STOCK=12;
    private final ExecutorService worker=Executors.newSingleThreadExecutor();
    private Reader job;
    private Library library=new Library();
    private Inventory inventory=new Inventory();
    private Node detail;
    private boolean contacts,compact;
    private String filter="",token;
    private LinearLayout root,body;
    private TextView status;
    private Button cancel;
    private File cache;
    private WebView printView;
    private SharedPreferences preferences;
    private int dp(int v){return Math.round(v*getResources().getDisplayMetrics().density);}
    private LinearLayout group(ViewGroup parent,boolean horizontal){
        LinearLayout box=new LinearLayout(this);
        box.setOrientation(horizontal?LinearLayout.HORIZONTAL:LinearLayout.VERTICAL);
        parent.addView(box,-1,-2);return box;
    }
    private TextView text(ViewGroup parent,String value,int size,int color,int bg,boolean bold){
        TextView v=new TextView(this);
        v.setText(value);v.setTextSize(size);v.setTextColor(color);v.setBackgroundColor(bg);
        if(bold)v.setTypeface(Typeface.DEFAULT_BOLD);
        v.setPadding(dp(14),dp(7),dp(14),dp(7));
        parent.addView(v,-1,-2);return v;
    }
    private Button button(LinearLayout parent,String title,Runnable run){
        Button b=new Button(this);
        b.setText(title);b.setAllCaps(false);b.setTextColor(ACCENT);b.setTextSize(14);
        b.setBackgroundResource(android.R.drawable.list_selector_background);
        b.setMinHeight(dp(48));b.setMinimumHeight(dp(48));b.setPadding(dp(12),dp(6),dp(12),dp(6));
        b.setOnClickListener(v->run.run());parent.addView(b);return b;
    }
    private LinearLayout bar(ViewGroup parent){
        HorizontalScrollView h=new HorizontalScrollView(this);parent.addView(h,-1,-2);
        h.setBackgroundColor(0xffffffff);return group(h,true);
    }
    private void say(String msg){status.setText(msg);}
    private void message(String title,String value){
        new AlertDialog.Builder(this).setTitle(title).setMessage(value).setPositiveButton(android.R.string.ok,null).show();
    }
    private String summary(){
        return library.invoices.size()+" ინვოისი   •   "+library.clients.size()+" კლიენტი   •   "+library.prices.size()+" ფასი";
    }
    @Override public void onCreate(Bundle state){
        super.onCreate(state);
        preferences=getSharedPreferences("view",0);
        compact=preferences.getBoolean("compact",false);
        cache=new File(getFilesDir(),"latest.zip");
        root=new LinearLayout(this);root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(0xfff3f6f9);setContentView(root);
        root.setOnApplyWindowInsetsListener((v,i)->{
            v.setPadding(i.getSystemWindowInsetLeft(),i.getSystemWindowInsetTop(),i.getSystemWindowInsetRight(),i.getSystemWindowInsetBottom());
            return i;
        });
        text(root,"GLG   /   ინვოისები     •     მხოლოდ კითხვა",16,0xffffffff,INK,true);
        LinearLayout tools=bar(root);
        button(tools,"Google Drive",this::drive);
        button(tools,"XML გახსნა",()->open(OPEN));
        button(tools,"საწყობი",()->open(STOCK));
        button(tools,"გასვლა",this::logout);
        status=text(root,"აირჩიეთ Drive ან გახსენით XML",13,SLATE,LIGHT,false);
        status.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
        cancel=button(root,"გაუქმება",this::stop);
        cancel.setVisibility(View.GONE);
        body=group(root,false);body.setLayoutParams(new LinearLayout.LayoutParams(-1,0,1));
        if(getIntent().getBooleanExtra("sample",false)){
            try(InputStream stream=getAssets().open("demo.xml")){
                library.add(new Reader().bytes(stream,100000));library.finish();
                if(Arrays.asList(getAssets().list("")).contains("fixture.xlsx"))try(InputStream in=getAssets().open("fixture.xlsx")){
                    Inventory test=Inventory.read(new Reader(),in);
                    if(test.size()!=14||test.warnings(library.invoices.get(0)).size()!=2)throw new IOException("Inventory fixture");
                }
                say("დემო   •   "+summary());show(library.invoices.get(0));return;
            }catch(Exception e){throw new IllegalStateException(e);}
        }
        home();
        if(cache.exists())run(r->r.cached(cache),data->{
            library=data;say(preferences.getString("folder","Drive")+" • "+new Date(cache.lastModified())+"\n"+summary());home();
        });
    }
    private void home(){
        detail=null;body.removeAllViews();
        LinearLayout tabs=bar(body);
        Button invoices=button(tabs,"ინვოისები",()->{contacts=false;filter="";home();});
        Button clients=button(tabs,"კლიენტები",()->{contacts=true;filter="";home();});
        Button selected=contacts?clients:invoices;selected.setSelected(true);selected.setBackgroundColor(LIGHT);
        EditText query=new EditText(this);query.setHint("ძებნა • ნომერი, სახელი, ს/კ");
        query.setSingleLine();query.setText(filter);query.setMinHeight(dp(48));body.addView(query,-1,-2);
        ListView list=new ListView(this);body.addView(list,-1,-1);
        List<Node> results=new ArrayList<>();
        Runnable update=()->{
            filter=query.getText().toString();
            String q=filter.toLowerCase(Locale.ROOT).trim();
            results.clear();
            List<String> names=new ArrayList<>();
            for(Node n:contacts?library.clients:library.invoices){
                Node c=contacts?n:n.node("Client");
                String name=c.get("Name");
                String label=contacts?name+"\n"+c.get("TaxId")+"  "+c.get("City")+"  "+c.get("Phone"):
                    "№ "+n.get("Number")+"     "+date(n)+"     "+money(n.amount())+"\n"+name;
                if((label+" "+c.get("TaxId")+" "+c.get("TradeName")).toLowerCase(Locale.ROOT).contains(q)){
                    names.add(label);results.add(n);
                }
            }
            if(names.isEmpty())names.add(q.isEmpty()?"გახსენით XML ან აირჩიეთ Drive საქაღალდე":"ვერ მოიძებნა");
            list.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_list_item_1,names){
                @Override public View getView(int i,View old,ViewGroup parent){
                    TextView v=(TextView)super.getView(i,old,parent);
                    v.setSingleLine(false);v.setTextSize(16);v.setTextColor(INK);v.setPadding(dp(15),dp(12),dp(15),dp(12));
                    v.setBackgroundColor(i%2==0?0xffffffff:0xfff3f6f9);return v;
                }
            });
        };
        query.addTextChangedListener(new TextWatcher(){
            public void beforeTextChanged(CharSequence s,int start,int count,int after){}
            public void onTextChanged(CharSequence s,int start,int before,int count){}
            public void afterTextChanged(Editable s){update.run();}
        });
        list.setOnItemClickListener((a,v,i,id)->{if(i<results.size())show(results.get(i));});
        update.run();list.requestFocus();
    }
    private String date(Node n){return java.time.LocalDate.parse(n.get("Date")).format(java.time.format.DateTimeFormatter.ofPattern("dd.MM.uuuu"));}
    private void section(String s){text(page,s,15,0xffffffff,compact?INK:0xff252525,true);}
    private LinearLayout page;
    private void info(String s){if(!s.trim().isEmpty())text(page,s.trim(),compact?14:16,INK,0xffffffff,false).setTextIsSelectable(true);}
    private String join(Node n,String... keys){
        List<String> values=new ArrayList<>();
        for(String key:keys)if(!n.get(key).isEmpty())values.add(n.get(key));
        return TextUtils.join("  •  ",values);
    }
    private void party(Node n){
        info(join(n,"TradeName","Name","TaxId")+"\n"+join(n,"City","Address","Phone"));
    }
    private void show(Node n){
        detail=n;body.removeAllViews();
        boolean bill="Invoice".equals(n.key);
        Node client=bill?n.node("Client"):n;
        LinearLayout actions=bar(body);
        button(actions,"‹ სია",this::home);
        if(bill){
            button(actions,compact?"თემა • Compact":"თემა • 2019",()->{
                compact=!compact;preferences.edit().putBoolean("compact",compact).apply();show(n);
            });
            button(actions,"PDF / ბეჭდვა",()->print(n));
        }
        String id=client.get("TaxId");
        if(!id.isEmpty())button(actions,"RS.ge",()->run(r->r.lookup(id),name->message("RS.ge • "+id,name)));
        ScrollView scroll=new ScrollView(this);body.addView(scroll,-1,-1);page=group(scroll,false);
        if(bill){
            section("№ "+n.get("Number")+"     •     "+date(n));
            party(n.node("Supplier"));
        }
        section("კლიენტი");party(client);
        if(bill){
            section("პროდუქცია   /   "+n.node("Items").children.size());
            Map<Node,String> warnings=inventory.warnings(n);
            for(Node item:n.node("Items").all("Item")){
                info(join(item,"Article","Name")+"\n"+item.get("Quantity")+" "+item.get("Unit")+" × "+item.get("UnitPrice")+" ₾   =   "+money(item.amount()));
                if(warnings.containsKey(item))text(page,warnings.get(item),14,0xff812a00,0xffffebcf,true);
            }
            text(page,"ჯამი დღგ-ს ჩათვლით     "+money(n.amount()),17,0xffffffff,0xff006653,true);
            section("საბანკო რეკვიზიტები");info(join(n.node("BankDetails"),"Bank","BankCode","Account"));info(n.get("Note"));
        }else{
            for(Node a:n.all("AddressPreset"))info(join(a,"Label","City","Address"));
            for(Node c:n.all("ContactPreset"))info(join(c,"Label","Person","Phone","Email"));
            section("ბოლო ფასები");
            for(Node p:library.prices)if(p.attr("clientId").equals(n.attr("id")))info(p.attr("productKey")+"   •   "+p.attr("amount")+" ₾");
        }
    }
    @Override public void onBackPressed(){if(job!=null)stop();else if(detail!=null)home();else super.onBackPressed();}
    private void open(int request){
        if(job!=null)return;
        Intent pick=new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*");
        pick.putExtra(Intent.EXTRA_ALLOW_MULTIPLE,request==OPEN);
        try{startActivityForResult(pick,request);}catch(ActivityNotFoundException e){message("XML",e.toString());}
    }
    private void drive(){
        if(job!=null)return;
        Reader r=start();
        AuthorizationRequest req=AuthorizationRequest.builder().setRequestedScopes(Collections.singletonList(
            new Scope("https://www.googleapis.com/auth/drive.readonly"))).build();
        Identity.getAuthorizationClient(this).authorize(req).addOnSuccessListener(this,res->{
            if(job!=r)return;
            try{
                if(res.hasResolution())startIntentSenderForResult(res.getPendingIntent().getIntentSender(),AUTH,null,0,0,0);
                else folders(res);
            }catch(Exception e){failed(r,e);}
        }).addOnFailureListener(this,e->failed(r,e));
    }
    private void folders(AuthorizationResult result)throws Exception{
        String access=result.getAccessToken();if(access==null)throw new IOException("Drive • OAuth");
        token=access;finishJob();
        run(r->r.list(access,null),list->{
            if(list.isEmpty()){message("Drive","საქაღალდე ვერ მოიძებნა");return;}
            new AlertDialog.Builder(this).setTitle("Drive • მხოლოდ კითხვა")
                .setAdapter(new ArrayAdapter<>(this,android.R.layout.simple_list_item_1,list),(d,i)->sync(access,list.get(i)))
                .setNegativeButton(android.R.string.cancel,null).show();
        });
    }
    private void sync(String access,Reader.Entry folder){
        new AlertDialog.Builder(this).setTitle(folder.name).setMessage("განახლდეს ტელეფონის ასლი? წინა ასლი შეიცვლება. Drive უცვლელი დარჩება.")
            .setNegativeButton(android.R.string.cancel,null).setPositiveButton("სინქრონიზაცია",(dialog,which)->{
                File tmp=new File(getCacheDir(),UUID.randomUUID()+".part");
                run(r->r.download(access,folder,tmp),data->{
                    try{
                        Files.move(tmp.toPath(),cache.toPath(),StandardCopyOption.ATOMIC_MOVE,StandardCopyOption.REPLACE_EXISTING);
                        preferences.edit().putString("folder",folder.name).apply();
                        library=data;contacts=false;filter="";inventory=new Inventory();home();say(folder.name+" • "+summary());
                    }catch(IOException e){message("Drive",e.getMessage());}
                },tmp);
            }).show();
    }
    private void logout(){
        new AlertDialog.Builder(this).setMessage("წაიშალოს ამ მოწყობილობის ასლი და დასრულდეს სესია?")
            .setNegativeButton(android.R.string.cancel,null).setPositiveButton("გასვლა",(d,w)->{
                stop();
                if(token!=null)Identity.getAuthorizationClient(this).clearToken(ClearTokenRequest.builder().setToken(token).build());
                token=null;preferences.edit().remove("folder").apply();
                library=new Library();inventory=new Inventory();filter="";home();
                say(cache.exists()&&!cache.delete()?"ასლი ვერ წაიშალა":"ლოკალური სესია დასრულდა");
            }).show();
    }
    @Override protected void onActivityResult(int code,int result,Intent intent){
        super.onActivityResult(code,result,intent);
        if(code==AUTH){
            if(job==null)return;
            if(result!=RESULT_OK||intent==null){stop();return;}
            try{folders(Identity.getAuthorizationClient(this).getAuthorizationResultFromIntent(intent));}
            catch(Exception e){failed(job,e);}return;
        }
        if(result!=RESULT_OK||intent==null||(code!=OPEN&&code!=STOCK))return;
        List<Uri> files=new ArrayList<>();
        ClipData clip=intent.getClipData();
        if(clip!=null)for(int i=0;i<clip.getItemCount();i++)files.add(clip.getItemAt(i).getUri());
        else if(intent.getData()!=null)files.add(intent.getData());
        if(files.isEmpty())return;
        if(code==STOCK){
            run(r->{try(InputStream in=getContentResolver().openInputStream(files.get(0))){return Inventory.read(r,in);}},
                stock->{inventory=stock;if(detail!=null)show(detail);say("საწყობი • "+stock.size()+" პროდუქტი");});
            return;
        }
        run(r->{
            Library data=new Library();int size=0;
            for(Uri uri:files)try(InputStream in=getContentResolver().openInputStream(uri)){
                byte[] b=r.bytes(in,16*Reader.MB);
                if((size+=b.length)>32*Reader.MB)throw new IOException("32 MB");
                data.add(b);
            }
            data.finish();return data;
        },data->{
            library=data;contacts=data.invoices.isEmpty();filter="";say("XML • "+summary());
            if(data.invoices.size()==1)show(data.invoices.get(0));else home();
        });
    }
    interface Task<T>{T execute(Reader r)throws Exception;}
    private Reader start(){job=new Reader();cancel.setVisibility(View.VISIBLE);say("მიმდინარეობს…");return job;}
    private void finishJob(){job=null;cancel.setVisibility(View.GONE);say(summary());}
    private void stop(){if(job!=null){job.stop();finishJob();say("გაუქმებულია");}}
    private void failed(Reader r,Exception e){
        if(r==null||r!=job)return;
        finishJob();message("GLG",e.getMessage()==null?"მონაცემები ვერ ჩაიტვირთა":e.getMessage());
    }
    private <T> void run(Task<T> task,Consumer<T> done){run(task,done,null);}
    private <T> void run(Task<T> task,Consumer<T> done,File tmp){
        if(job!=null)return;
        Reader r=start();
        worker.execute(()->{
            try{
                T data=task.execute(r);
                runOnUiThread(()->{
                    try{if(job==r){finishJob();done.accept(data);}}
                    finally{if(tmp!=null)tmp.delete();}
                });
            }catch(Exception e){if(tmp!=null)tmp.delete();runOnUiThread(()->failed(r,e));}
        });
    }
    private void print(Node bill){
        if(printView!=null)printView.destroy();
        printView=new WebView(this);
        printView.getSettings().setBlockNetworkLoads(true);
        printView.setWebViewClient(new WebViewClient(){
            @Override public void onPageFinished(WebView view,String url){
                if(view!=printView||isDestroyed())return;
                String title="Invoice-"+bill.get("Number");
                ((PrintManager)getSystemService(PRINT_SERVICE)).print(title,view.createPrintDocumentAdapter(title),
                    new PrintAttributes.Builder().setMediaSize(PrintAttributes.MediaSize.ISO_A4).build());
            }
        });
        printView.loadDataWithBaseURL(null,Paper.render(bill,compact),"text/html","UTF-8",null);
    }
    @Override protected void onDestroy(){stop();worker.shutdownNow();if(printView!=null)printView.destroy();super.onDestroy();}
}
