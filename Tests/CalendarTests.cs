using System;
using System.IO;

public class CalendarTests
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
        Console.WriteLine("PASS " + what);
    }
    public static void Main()
    {
        var d = new DeadlineData { Name = "Test", Local = new DateTime(2027, 2, 7, 17, 30, 0) };
        var day = new DateTime(2026, 12, 19);
        var january = new DateTime(2027,1,1);
        var range=new CalendarRange(day,january);
        Check(range.Count==14 && range.Months==2 && range.Length(0)==13 && range.Length(1)==1 && range.Begin(1)==january,"14 inclusive dates across New Year");
        var example=new DeadlineData{Start=day,Local=january};
        for(int i=0;i<14;i++) if(example.DaysLeft(day.AddDays(i))!=13-i)throw new Exception("day label");
        Check(example.DaysLeft(january)==0,"all 14 labels, deadline zero");
        Check(new CalendarRange(day,day).Count==1,"same day countdown");
        var leap=new CalendarRange(new DateTime(2024,2,28),new DateTime(2024,3,1));
        Check(leap.Count==3 && leap.Length(0)==2,"leap day included");
        var big = new CalendarRange(day,day.AddYears(100));
        Check(big.Count==36525 && big.MonthAt(big.Top(big.End))==big.Months-1 && big.Top(day)==26,"100 year indexing");
        var fileName=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".xml");
        try {
            var a=DeadlineData.SaveEvent(fileName,null,"First",day.AddDays(50),day.AddHours(15),null);
            a=DeadlineData.Load(fileName,day.AddDays(10));
            Check(a.Start==day && !a.SuggestedStart,"creation date persisted through restart");
            Check(a.Summary(day).Total==0 && a.Summary(day).Unmarked==0,"first day 0/0");
            a.Cycle(day,day);Check(a.Summary(day).Positive==1 && a.Summary(day).Total==1,"marked first day 1/1");
            a.Cycle(day,day);Check(a.Summary(day).Negative==1 && a.Summary(day).Positive==0,"negative replaces positive");
            a.Cycle(day,day);Check(a.Summary(day).Total==0,"clear today restores 0/0");
            var now=day.AddDays(10);
            for(int i=0;i<9;i++){a.Cycle(day.AddDays(i),now);if(i>=7)a.Cycle(day.AddDays(i),now);}
            var stats=a.Summary(now);
            Check(stats.Positive==7 && stats.Negative==2 && stats.Unmarked==1 && stats.Total==10 && stats.Elapsed==10 && stats.Remaining==40,"7/10 2/10 1/10, 10 of 50 elapsed");
            a.Cycle(now,now);stats=a.Summary(now);
            Check(stats.Total==11 && stats.Positive==8 && stats.Elapsed==10,"evaluated today changes denominator only for marks");
            Check(a.Summary(now.AddDays(1)).Total==11 && a.Summary(now.AddDays(2)).Unmarked==2,"midnight rollover avoids double counting");
            a=DeadlineData.SaveEvent(fileName,a,"Shorter",day.AddDays(4),now,now);
            a=DeadlineData.Load(fileName,now);
            Check(a.Start==day && a.Marks.Count==10 && a.Summary(now).Total==5 && a.Summary(now).Positive==5 && a.Summary(now).Remaining==0,"edit hides but retains historical marks");
            a=DeadlineData.SaveEvent(fileName,a,"Longer",day.AddDays(50),now,null);
            Check(a.Summary(now).Positive==8 && a.Start==day,"extension restores historical marks");
            File.WriteAllText(fileName,"<DeadlineData><Name>Older</Name><Local>2027-01-01T00:00:00</Local><Marks><DayMark><Date>2026-12-02T00:00:00</Date><Value>-1</Value></DayMark></Marks></DeadlineData>");
            File.SetCreationTime(fileName,day.AddHours(2));
            a=DeadlineData.Load(fileName,now);
            Check(a.Start==day && a.SuggestedStart && a.Marks.Count==1 && a.Summary(now).Negative==0 && File.Exists(fileName+".pre-range"),"legacy creation recovery, backup, excluded mark saved");
            a=DeadlineData.SaveEvent(fileName,a,a.Name,a.Local,now,day.AddDays(-17));
            a=DeadlineData.Load(fileName,now);
            Check(!a.SuggestedStart && a.Start==day.AddDays(-17) && a.Summary(now).Negative==1,"legacy correction persists");
        }finally{File.Delete(fileName);File.Delete(fileName+".pre-range");}
        DateTime local;
        string error;
        Check(DeadlineData.TryTarget("2026-12-19","",out local,out error) && local == day && local.Kind == DateTimeKind.Unspecified, "blank time uses local midnight");
        Check(DeadlineData.TryTarget("2024-02-29","09:08",out local,out error) && local == new DateTime(2024,2,29,9,8,0), "editor accepts valid leap date and 24-hour time");
        Check(!DeadlineData.TryTarget("2025-02-29","",out local,out error) && !DeadlineData.TryTarget("2025-02-28","24:00",out local,out error), "editor rejects invalid dates and times");
        Check(d.DaysLeft(day.AddHours(23)) == 50 && d.DaysLeft(day.AddDays(1)) == 49, "calendar midnight and year boundary");
        Check(d.DaysLeft(new DateTime(2024, 2, 28)) - d.DaysLeft(new DateTime(2024, 3, 1)) == 2, "leap day");
        Check(DeadlineData.Countdown(50*86400+6*3600+42*60+18) == "50 : 06 : 42 : 18", "live countdown format");
        var target = new DateTimeOffset(d.Local);
        Check(d.SecondsLeft(target.AddMilliseconds(-1)) == 1 && d.SecondsLeft(target) == 0 && DeadlineData.Countdown(d.SecondsLeft(target.AddSeconds(10))) == "Completed", "expiry");
        d.Cycle(day.AddDays(1), day);
        Check(d.Marks.Count == 0, "future date protected");
        d.Cycle(day, day);
        Check(d.Mark(day) == 1, "positive");
        d.Cycle(day, day.AddDays(1));
        Check(d.Mark(day) == -1, "negative");
        string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".xml");
        try {
            Disk.Save(file, d);
            d = Disk.Load<DeadlineData>(file);
            Check(d.Mark(day) == -1 && d.Name == "Test" && d.SecondsLeft(target) == 0, "deadline and evaluation persistence");
            d.Cycle(day, day.AddDays(1));
            Disk.Save(file, d);
            Check(Disk.Load<DeadlineData>(file).Mark(day) == 0, "clear evaluation");
        } finally { File.Delete(file); }
    }
}
