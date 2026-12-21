using System;
using System.Collections.Generic;
using System.Linq;

// Half-open session intervals. Split at local midnight before comparing clocks.
public class SpanRow {
    public DateTime From,To;
    public long Offset;
    public int Kind; // focus, away, rest, master, untracked
    public Session Source;
    public long Length {get{return (To-From).Ticks;}}
    public static IEnumerable<SpanRow> Read(Session s,bool master=false){
        long offset=0;
        int kind=master?3:0;
        bool offline=false;
        DateTime at=s.Start;
        foreach(var e in s.Events.Concat(new[]{new Entry{OffsetTicks=s.ElapsedTicks,At=s.LastSample,Kind=Activity.End}})){
            long left=e.OffsetTicks-offset;
            while(left>0){
                long size=Math.Min(left,(at.Date.AddDays(1)-at).Ticks);
                int state = offline && kind != 2 ? 4 : kind;
                if (state != 4 || !s.FixedRun)
                    yield return new SpanRow{From=at,To=at.AddTicks(size),Offset=offset,Kind=state,Source=s};
                left-=size;offset+=size;at=at.AddTicks(size);
            }
            if(e.Kind==Activity.Gap||e.Kind==Activity.Recovery)at=e.At;
            if(master)continue;
            if(e.Kind==Activity.Offline)offline=true;
            if(e.Kind==Activity.Recovery)offline=false;
            switch(e.Kind){
                case Activity.Leave:kind=1;break;
                case Activity.Rest:kind=2;break;
                case Activity.Return:case Activity.Work:kind=0;break;
            }
        }
    }
}
public class Report {
    public long[] All=new long[5],Inside=new long[4];
    public List<SpanRow> Rows;
    public long Master {get{return All[3];}}
    public long Total {get{return All[0]+All[1]+All[2]+All[4];}}
    public double Rate {get{return Master==0?0:100.0*Inside[0]/Master;}}
    public Report(IEnumerable<SpanRow> rows){
        Rows=rows.OrderBy(x=>x.From).ToList();
        foreach(var x in Rows)All[x.Kind]+=x.Length;
        foreach(var m in Rows.Where(x=>x.Kind==3)){
            DateTime cursor=m.From;
            foreach(var x in Rows){
                if(x.From>=m.To)break;
                if(x.Kind>=3||x.To<=cursor)continue;
                var start=x.From>cursor?x.From:cursor;
                cursor=x.To<m.To?x.To:m.To;
                Inside[x.Kind]+=(cursor-start).Ticks;
            }
        }
        Inside[3]=Master-Inside.Sum();
    }
    public bool Earned(Report prior,int points){
        return Master>0 && prior!=null && prior.Master>0 && Rate-prior.Rate>=points-1e-8;
    }
}
