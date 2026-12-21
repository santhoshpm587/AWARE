using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;

class CoreTests
{
    static long seconds;
    static DateTime epoch = new DateTime(2026,12,31,23,59,40,DateTimeKind.Local);
    static string folder = Path.Combine(Path.GetTempPath(), "AwareTest-" + Guid.NewGuid().ToString("N"));
    static Tracker Open() { return new Tracker(folder, () => seconds * TimeSpan.TicksPerSecond, () => epoch.AddSeconds(seconds)); }
    static void Check(bool valid, string name)
    {
        if (!valid) throw new Exception("FAILED " + name);
        Console.WriteLine("PASS " + name);
    }

    static void Main(string[] args)
    {
        Tracker t = Open();
        t.Start(TimeSpan.Zero);
        seconds = 20; t.Toggle();
        seconds = 30; t.Toggle();
        seconds = 45;
        Session s = t.Finish();
        Check(s.Focus.TotalSeconds == 35 && s.Elapsed.TotalSeconds == 45 &&
            s.Away.TotalSeconds == 10 && s.Breaks == 1 && s.Wanders == 0, "A: 35 focused, 10 distracted, 45 elapsed");
        Check(s.Start.Year == 2026 && s.End.Year == 2027, "year transition");
        t.Rename(s," ");
        Check(!String.IsNullOrWhiteSpace(Open().History().Single().Name), "blank name");
        t.Rename(s,"Named");
        s = Open().History().Single();
        Check(s.Name == "Named" && s.Events.Count == 5 && s.Focus.TotalSeconds == 35, "F: session persistence");
        t.Rename(s, "  Work\u0001 & \U0001F4DA\ud800 ");
        t.Rename(s, " \u0001");
        Check(Open().History().Single().Name == "Work & \U0001F4DA", "pasted controls filtered, Unicode retained");
        int count = 0;
        t.Reached += () => count++;
        t.Start(TimeSpan.FromSeconds(5));
        for(int i=0; i<3; i++){seconds++; t.Wander();}
        Check(t.Active.Wanders == 3 && t.Active.Breaks == 0 && t.Active.Focus.TotalSeconds == 3 &&
            t.Active.Events.Skip(1).Select(e=>e.At).Distinct().Count() == 3, "B: three timestamped wanders");
        t.Undo(); Check(t.Active.Wanders == 2, "undo wander");
        t.Toggle(); seconds += 5; t.Tick(); Check(count == 1, "target runs while away");
        t.Toggle(); seconds += 2; t.Tick(); seconds += 2; t.Tick(); t.Undo();
        Check(count == 1 && t.Active.Overtime.TotalSeconds == 7 && t.Active.Events.Count(e=>e.Kind==Activity.Target)==1, "C: single target callback and overtime");
        t.Finish();
        t.Start(TimeSpan.Zero);
        seconds++; t.Toggle(); seconds += 3; t.Toggle(); seconds++; t.Undo();
        Check(t.Active.Distracted && t.Active.CurrentBreak.TotalSeconds == 4, "undo return");
        t.Undo();
        Check(t.Active.Focus.TotalSeconds == 5 && t.Active.Breaks == 0, "undo break start");
        t.Wander(); seconds++; t.Toggle(); seconds+=5; t.Tick();
        seconds+=3600; t = Open(); t.Tick(); t.Wander();
        Check(t.Recovered && t.Active.Wanders == 1 && t.Active.Focus.TotalSeconds == 6 &&
            t.Active.Away.TotalSeconds == 5, "I: recovered checkpoint excludes downtime");
        t.Resume(); seconds+=2; t.Toggle(); seconds++; t.Checkpoint();
        seconds+=3600; t = Open(); s=t.Finish();
        Check(s.Focus.TotalSeconds == 7 && s.Away.TotalSeconds == 7 && s.End == epoch.AddSeconds(seconds-3600), "resume and finish at checkpoint");
        // Recreate the narrow crash window between committing End and archiving.
        File.Move(Path.Combine(folder, "sessions", s.Id + ".xml"), Path.Combine(folder, "active.xml"));
        t = Open();
        Check(t.Active == null && t.History().Count(record => record.Id == s.Id) == 1,
              "completed checkpoint archived exactly once");
        count = 0;
        t.Reached += () => count++;
        t.Start(TimeSpan.FromSeconds(5));
        seconds += 2; t.Toggle(); seconds += 4; t.Undo();
        Check(count == 1 && t.Active.Overtime.TotalSeconds == 1 && t.Active.Breaks == 0,
              "undo restoring focus across target");
        seconds += 1000; t = Open(); t.Reached += () => count++;
        t.Resume(); seconds += 3; t.Tick(); t.Undo();
        Check(count == 1 && t.Active.Focus.TotalSeconds == 9 && t.Active.Events.Last().Kind == Activity.Recovery,
              "no duplicate notification or undo past recovery");
        t.Toggle(); seconds += 7; t.Wander(); s = t.Finish();
        Check(s.Away.TotalSeconds == 7 && s.Wanders == 0 && s.Breaks == 1 && !s.Distracted &&
              s.Events[s.Events.Count - 2].DurationTicks == s.Away.Ticks, "finish while away closes interval");
        t.Start(TimeSpan.Zero); seconds += 3;
        epoch = epoch.AddHours(8); t.Toggle(); seconds += 6;
        epoch = epoch.AddHours(-9); s = t.Finish();
        Check(s.End < s.Start && s.Focus.TotalSeconds == 3 && s.Away.TotalSeconds == 6,
              "wall time jumps do not affect awake totals");
        t=Open();
        int alerts=0,checks=0;
        t.Alert+=msg=>alerts++;t.Master.Alert+=msg=>checks++;
        t.Master.Start(TimeSpan.Zero);seconds+=600;t.Master.Tick();
        t.Start(TimeSpan.Zero);t.Toggle();seconds+=300;t.Tick();seconds+=300;t.Tick();t.Master.Tick();
        Check(alerts==2&&checks==2,"5 minute away and 10 minute master reminders");
        t.Finish();t.Master.Finish();seconds+=600;t.Master.Tick();Check(checks==2,"no master checks when off");
        t.Start(TimeSpan.Zero,new Rhythm{MealRound=4});
        seconds+=50*60;t.Tick();Check(t.Active.Resting,"first break");
        seconds+=170*60;t.Tick();Check(t.Active.Resting&&t.Active.Stage==7,"meal after 40 minutes");
        seconds+=20*60;t.Tick();Check(!t.Active.Resting&&t.Active.Stage==8,"meal ends without gap");
        seconds+=240*60+15;t.Tick();s=t.Finish();
        Check(s.Complete&&s.Focus.TotalMinutes==390&&s.Planned==90*TimeSpan.TicksPerMinute&&s.Events.Count(x=>x.Kind==Activity.Rest)==8,"8h with final break, meal and late tick");
        Check(SpanRow.Read(s).Where(x=>x.Kind==2).Sum(x=>x.Length)==s.Planned,"timeline matches plan");
        seconds+=30;t.Start(TimeSpan.Zero);seconds+=120;t.Master.Start(TimeSpan.Zero);
        seconds+=60;t.Toggle();seconds+=120;t.Finish();seconds+=60;
        var m=t.Master.Finish();
        var r=new Report(SpanRow.Read(t.History().First()).Concat(SpanRow.Read(m,true)));
        Check(r.Inside[0]==TimeSpan.TicksPerMinute && r.Inside[1]==2*TimeSpan.TicksPerMinute && r.Inside[3]==TimeSpan.TicksPerMinute && r.Rate==25,"partial master overlap and gap");
        Check(SpanRow.Read(t.History().Last()).Select(x=>x.From.Date).Distinct().Count()==2,"report splits midnight");
        t.Master.Start(TimeSpan.Zero);
        t.Start(TimeSpan.Zero,new Rhythm());seconds+=45*60;t.Toggle();seconds+=5*60;t.Tick();
        Check(t.Active.Resting&&!t.Active.Distracted&&t.Active.Away.TotalMinutes==5&&t.Active.Focus.TotalMinutes==45,"away closes exactly at automatic break");
        seconds+=10*60;t.Tick();
        Check(t.Active.Stage==2&&!t.Active.Resting,"work resumes on original schedule");
        seconds+=420*60;t.Tick();s=t.Finish();seconds+=60;t.Master.Tick();
        Check(s.Elapsed.TotalHours==8&&s.Focus.TotalMinutes==395&&s.Planned==80*TimeSpan.TicksPerMinute&&t.Master.Active.Elapsed.TotalMinutes==481,"no extension and master continues after final break");
        t.Master.Finish();
        t.StartMaster(new Rhythm());
        DateTime stop=t.Active.MasterEndUtc;
        Check(t.Finish()==null&&stop==t.Active.Start.ToUniversalTime().AddHours(8),"master cannot end early");
        t.MealShortcut();Check(t.Active.MealUsed==0,"meal unavailable during focus");
        seconds+=50*60;t.Tick();seconds+=4*60;t.MealShortcut();
        Check(t.Active.MealUsed==1&&t.Active.Boundary==70*TimeSpan.TicksPerMinute,"meal uses current break start");
        seconds+=16*60;t.Tick();
        Check(!t.Active.Resting&&t.Active.Boundary==110*TimeSpan.TicksPerMinute,"following focus is 40 min");
        seconds+=40*60;t.MealShortcut();
        Check(t.Active.MealUsed==1&&t.Active.Events.Count(x=>x.Kind==Activity.Meal)==1,"meal limited to once");
        seconds+=30*60;t=Open();
        Check(!t.Recovered&&t.Active.MasterEndUtc==stop&&t.Active.MealUsed==1&&t.Active.UntrackedTicks==20*TimeSpan.TicksPerMinute,"restart preserves meal and excludes missed work");
        File.Delete(Path.Combine(folder,"active.xml"));
        t=Open();Check(t.Active.MasterEndUtc==stop,"master checkpoint fallback");
        seconds+=400*60;t=Open();
        s=t.History().First();
        Check(t.Active==null&&s.End.ToUniversalTime()==stop&&s.Elapsed.TotalHours==8&&s.Planned==90*TimeSpan.TicksPerMinute,"offline auto finish exactly on time");
        r=new Report(SpanRow.Read(s).Concat(SpanRow.Read(s,true)));
        Check(r.Inside[3]==s.UntrackedTicks&&r.Inside[0]==s.Focus.Ticks&&r.Inside[2]==s.Planned,"offline timeline reconciles");
        t.StartMaster(new Rhythm());seconds+=470*60;t.MealShortcut();
        Check(t.Active.MealUsed==0,"final break cannot become meal");
        seconds+=610;t.Tick();s=t.Finish();
        Check(s.Elapsed.TotalHours==8&&s.End.ToUniversalTime()==s.MasterEndUtc,"late live tick capped");
        t.StartMaster(new Rhythm());
        seconds += 45*60;
        t.SetUnavailable(Tracker.Locked,true);
        t.SetUnavailable(Tracker.Disconnected,true);
        seconds += 15*60;
        t.SetUnavailable(Tracker.Locked,false);
        seconds += 5*60;
        t.SetUnavailable(Tracker.Disconnected,false);
        seconds += 60;
        t.Tick();
        Check(t.Active.Focus.TotalMinutes==46 && t.Active.UntrackedTicks==10*TimeSpan.TicksPerMinute &&
              t.Active.Planned==10*TimeSpan.TicksPerMinute && !t.Active.Offline,
              "overlapping lock and profile switch preserve breaks");
        seconds += 8*3600;
        t.Finish();
        long slept=0;
        t = new Tracker(folder,()=>seconds*TimeSpan.TicksPerSecond,
            ()=>epoch.AddSeconds(seconds+slept),false,()=>slept*TimeSpan.TicksPerSecond);
        t.Start(TimeSpan.Zero);
        seconds+=20;
        t.Toggle();
        seconds+=5;
        t.SetUnavailable(Tracker.Suspended,true);
        slept+=300;
        t.SetUnavailable(Tracker.Suspended,false);
        seconds+=10;
        s=t.Finish();
        r=new Report(SpanRow.Read(s));
        Check(s.Focus.TotalSeconds==30 && s.Away.TotalSeconds==5 && r.All[4]==300*TimeSpan.TicksPerSecond &&
              r.Total==s.ElapsedTicks,"standalone sleep ends distraction and reconciles history");
        t.Start(TimeSpan.FromMinutes(1));
        slept+=90;
        s=t.Finish();
        Check(s.UntrackedTicks==90*TimeSpan.TicksPerSecond && s.Notified,"sleep fallback without power message");
        t = new Tracker(folder);
        Stopwatch watch = Stopwatch.StartNew();
        t.Start(TimeSpan.Zero);
        Thread.Sleep(150);
        s=t.Finish();
        Check(s.Elapsed.TotalMilliseconds >= 100 && s.Elapsed <= watch.Elapsed + TimeSpan.FromMilliseconds(100), "Windows awake clock");
        if(args.Contains("--real"))
        {
            t.Start(TimeSpan.Zero);
            Thread.Sleep(20000); t.Toggle();
            Thread.Sleep(10000); t.Toggle();
            Thread.Sleep(15000); s=t.Finish();
            Check(Math.Abs(s.Focus.TotalSeconds-35)<1 && Math.Abs(s.Away.TotalSeconds-10)<1 &&
                  Math.Abs(s.Elapsed.TotalSeconds-45)<1 && s.Breaks==1,
                  "A real focus=" + s.Focus + " away=" + s.Away + " elapsed=" + s.Elapsed);
        }
        Directory.Delete(folder, true);
    }
}
