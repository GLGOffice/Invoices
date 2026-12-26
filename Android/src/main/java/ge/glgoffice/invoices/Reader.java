package ge.glgoffice.invoices;

import android.net.Uri;
import org.json.*;
import java.io.*;
import java.net.*;
import java.util.*;
import java.util.zip.*;

final class Reader {
    static final int MB=1024*1024;
    volatile boolean cancelled;
    volatile HttpURLConnection active;
    void stop(){
        cancelled=true;
        HttpURLConnection c=active;
        if(c!=null)new Thread(c::disconnect).start();
    }
    void check()throws InterruptedIOException{if(cancelled||Thread.interrupted())throw new InterruptedIOException();}
    byte[] bytes(InputStream input,int limit)throws IOException{
        ByteArrayOutputStream out=new ByteArrayOutputStream();
        byte[] block=new byte[16384];
        for(int n;(n=input.read(block))!=-1;){
            check();
            if(out.size()+n>limit)throw new IOException("ფაილი ძალიან დიდია");
            out.write(block,0,n);
        }
        return out.toByteArray();
    }
    byte[] get(String url,String token,String body)throws Exception{
        check();
        HttpURLConnection c=(HttpURLConnection)new URL(url).openConnection();
        active=c;
        try{
            c.setConnectTimeout(15000);c.setReadTimeout(25000);c.setInstanceFollowRedirects(false);
            if(token!=null)c.setRequestProperty("Authorization","Bearer "+token);
            if(body!=null){
                c.setRequestMethod("POST");c.setDoOutput(true);
                c.setRequestProperty("Content-Type","application/json");
                try(OutputStream out=c.getOutputStream()){out.write(body.getBytes("UTF-8"));}
            }
            int code=c.getResponseCode();
            if(code!=200)throw new IOException("HTTP "+code);
            try(InputStream in=c.getInputStream()){return bytes(in,16*MB);}
        }finally{active=null;c.disconnect();}
    }
    String lookup(String id)throws Exception{
        if(!id.matches("[0-9]{9}([0-9]{2})?"))throw new IOException("ს/კ");
        Object result=new JSONTokener(new String(get("https://xdata.rs.ge/TaxPayer/RSPublicInfo",null,
            new JSONObject().put("IdentCode",id).toString()),"UTF-8")).nextValue();
        if(result instanceof JSONArray&&((JSONArray)result).length()==1)
            return ((JSONArray)result).getJSONObject(0).getString("FullName");
        throw new IOException("RS.ge • ვერ მოიძებნა");
    }
    static final String API="https://www.googleapis.com/drive/v3/";
    static final class Entry {
        final String id,name;
        Entry(JSONObject obj)throws Exception{id=obj.getString("id");name=obj.getString("name");}
        public String toString(){return name+" • "+id;}
    }
    List<Entry> list(String token,String folder)throws Exception{
        return files(token,folder,false);
    }
    byte[] file(String token,Entry e)throws Exception{
        return get(API+"files/"+Uri.encode(e.id)+"?alt=media&supportsAllDrives=true",token,null);
    }
    List<Entry> files(String token,String folder,boolean workbook)throws Exception{
        if(folder!=null&&!folder.matches("[A-Za-z0-9_-]+"))throw new IOException("Folder");
        String q="trashed=false and "+(folder==null?"mimeType='application/vnd.google-apps.folder'":"'"+folder+"' in parents");
        String page="";
        List<Entry> result=new ArrayList<>();
        Set<String> names=new TreeSet<>(String.CASE_INSENSITIVE_ORDER);
        do{
            String url=API+"files?fields=nextPageToken,incompleteSearch,files(id,name,mimeType)&pageSize=1000&supportsAllDrives=true&includeItemsFromAllDrives=true&q="+Uri.encode(q);
            if(!page.isEmpty())url+="&pageToken="+Uri.encode(page);
            JSONObject data=new JSONObject(new String(get(url,token,null),"UTF-8"));
            if(data.optBoolean("incompleteSearch"))throw new IOException("Drive • არასრული სია");
            JSONArray files=data.getJSONArray("files");
            for(int i=0;i<files.length();i++){
                JSONObject obj=files.getJSONObject(i);
                Entry e=new Entry(obj);
                if(folder!=null){
                    String lower=e.name.toLowerCase(Locale.ROOT);
                    if(obj.optString("mimeType").endsWith(".folder"))continue;
                    if(workbook?!(lower.endsWith(".xlsx")||lower.endsWith(".xlsm")):!lower.endsWith(".xml"))continue;
                    if(!names.add(e.name))throw new IOException("დუბლიკატი • "+e.name);
                }
                result.add(e);
            }
            page=data.optString("nextPageToken");
        }while(!page.isEmpty());
        result.sort(Comparator.comparing(e->e.name,String.CASE_INSENSITIVE_ORDER));
        return result;
    }
    Library download(String token,Entry folder,File tmp)throws Exception{
        Library data=new Library();
        int size=0,i=0;
        try(ZipOutputStream out=new ZipOutputStream(new FileOutputStream(tmp))){
            for(Entry e:list(token,folder.id)){
                byte[] xml=get(API+"files/"+Uri.encode(e.id)+"?alt=media&supportsAllDrives=true",token,null);
                if((size+=xml.length)>32*MB)throw new IOException("32 MB");
                try{data.add(xml);}catch(Exception ex){throw new IOException(e.name+" • "+ex.getMessage());}
                out.putNextEntry(new ZipEntry(++i+".xml"));out.write(xml);out.closeEntry();
            }
        }
        if(i==0)throw new IOException("XML ვერ მოიძებნა");
        data.finish();check();return data;
    }
    Library cached(File cache)throws Exception{
        Library data=new Library();
        try(ZipInputStream in=new ZipInputStream(new FileInputStream(cache))){
            while(in.getNextEntry()!=null)data.add(bytes(in,16*MB));
        }
        data.finish();return data;
    }
}
