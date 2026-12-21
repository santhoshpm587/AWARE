using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Serialization;

public enum Activity
{
    Start, Wander, Leave, Return, FocusResumed, Target, End, Recovery, Rest, Work, Gap, Reminder, CheckIn, Meal, Offline
}

public class Entry
{
    public Activity Kind { get; set; }
    public DateTime At { get; set; }
    public long OffsetTicks { get; set; }
    public long DurationTicks { get; set; }

    [XmlIgnore]
    public string Text
    {
        get
        {
            switch (Kind)
            {
                case Activity.Start: return "Session started";
                case Activity.Wander: return "Mind wander recorded";
                case Activity.Leave: return "Timed distraction started";
                case Activity.Return:
                    TimeSpan span = TimeSpan.FromTicks(DurationTicks);
                    return String.Format(CultureInfo.InvariantCulture,
                        "Timed distraction ended  ·  {0:00}:{1:00}:{2:00}",
                        (long)span.TotalHours, span.Minutes, span.Seconds);
                case Activity.FocusResumed: return "Focus resumed";
                case Activity.Target: return "Target reached";
                case Activity.End: return "Session ended";
                case Activity.Recovery: return "Tracking resumed";
                case Activity.Meal: return "Meal selected";
                case Activity.Offline: return "Offline · work time untracked";
                case Activity.Rest: return "Planned break";
                case Activity.Work: return "Next focus block";
                case Activity.Gap: return "Clock adjusted or system resumed";
                case Activity.Reminder: return "Away reminder";
                case Activity.CheckIn: return "Master check-in";
                default: throw new InvalidDataException();
            }
        }
    }
}

// Offsets are awake time since session start, independent of wall-clock changes.
// Persist ticks explicitly because .NET Framework XmlSerializer omits TimeSpan.
public class Rhythm
{
    public int Rounds=8, Work=50, Rest=10, MealRound=0, Meal=20;
    public long Cycle { get { return (Work+Rest)*TimeSpan.TicksPerMinute; } }
    public long Total { get { return Cycle*Rounds; } }
    public long BreakAt(int round) {
        return Cycle*round-(round==MealRound?Meal:Rest)*TimeSpan.TicksPerMinute;
    }
    public bool Valid() {
        return Rounds>=1 && Rounds<=48 && Work>=1 && Work<=240 && Rest>=1 && Rest<=120 &&
          MealRound>=0 && MealRound<=Rounds && Meal>=1 && Meal<=360 &&
          (MealRound==0 || (Meal>=Rest && Meal<Work+Rest));
    }
}

public class Session
{
    public Rhythm Plan;
    public DateTime MasterStartUtc, MasterEndUtc;
    public long UntrackedTicks;
    public bool Offline;
    public int MealUsed;
    [XmlIgnore] public bool FixedRun {get{return MasterEndUtc!=default(DateTime);}}
    public int Stage;
    public long RestTicks;
    public long? RestStart;
    [XmlIgnore] public bool Resting {get{return RestStart.HasValue;}}
    [XmlIgnore] public long Planned {get{return RestTicks+(Resting?ElapsedTicks-RestStart.Value:0);}}
    [XmlIgnore] public long Boundary {get{return Resting?Plan.Cycle*(Stage/2+1)+(MealUsed==Stage/2+1?(Plan.Meal-Plan.Rest)*TimeSpan.TicksPerMinute:0):Plan.BreakAt(Stage/2+1);}}
    [XmlIgnore] public bool Complete {get{return Plan!=null && ElapsedTicks>=Plan.Total;}}
    public string Id { get; set; }
    public string Name { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public DateTime LastSample { get; set; }
    public long TargetTicks { get; set; }
    public long ElapsedTicks { get; set; }
    public long ClosedAwayTicks { get; set; }
    public long? AwaySince { get; set; }
    public int Wanders { get; set; }
    public int Breaks { get; set; }
    public bool Notified { get; set; }
    public List<Entry> Events { get; set; }

    public Session() { Events = new List<Entry>(); }

    [XmlIgnore] public TimeSpan Target { get { return TimeSpan.FromTicks(TargetTicks); } }
    [XmlIgnore] public TimeSpan Elapsed { get { return TimeSpan.FromTicks(ElapsedTicks); } }
    [XmlIgnore] public TimeSpan Focus { get { return Elapsed - Away - TimeSpan.FromTicks(Planned+UntrackedTicks); } }
    [XmlIgnore] public TimeSpan Away { get { return TimeSpan.FromTicks(ClosedAwayTicks) + CurrentBreak; } }
    [XmlIgnore] public bool Distracted { get { return AwaySince.HasValue; } }
    [XmlIgnore] public TimeSpan CurrentBreak
    {
        get { return TimeSpan.FromTicks(ElapsedTicks - (AwaySince ?? ElapsedTicks)); }
    }
    [XmlIgnore] public TimeSpan Overtime
    {
        get { return TargetTicks > 0 && Elapsed > Target ? Elapsed - Target : TimeSpan.Zero; }
    }

    internal Session Copy()
    {
        Session s = (Session)MemberwiseClone();
        s.Events = new List<Entry>(Events);
        return s;
    }

    internal void Add(Activity kind)
    {
        Entry e = new Entry { Kind = kind, At = LastSample, OffsetTicks = ElapsedTicks };
        switch (kind)
        {
            case Activity.Wander: Wanders++; break;
            case Activity.Leave: Breaks++; AwaySince = ElapsedTicks; break;
            case Activity.Return:
                e.DurationTicks = CurrentBreak.Ticks;
                ClosedAwayTicks += e.DurationTicks;
                AwaySince = null;
                break;
            case Activity.Rest: RestStart=ElapsedTicks; Stage++; break;
            case Activity.Work: RestTicks+=ElapsedTicks-RestStart.Value; RestStart=null; Stage++; break;
            case Activity.Target: Notified = true; break;
            case Activity.End: End = LastSample; break;
        }
        Events.Add(e);
    }

    internal bool UndoLast()
    {
        int index = Events.Count - 1;
        while(index>0 && Events[index].Kind==Activity.Target)index--;
        int stop=index+1;
        Entry last = Events[index];
        switch (last.Kind)
        {
            case Activity.Wander: Wanders--; break;
            case Activity.Leave: Breaks--; AwaySince = null; break;
            case Activity.FocusResumed:
                Entry end = Events[--index];
                ClosedAwayTicks -= end.DurationTicks;
                AwaySince = end.OffsetTicks - end.DurationTicks;
                break;
            default: return false; // Never reverse a delivered notification or a recovery.
        }
        Events.RemoveRange(index, stop - index);
        return true;
    }
}

// Single writer on the UI thread. Commit each edit before publishing it to the UI.
public class Tracker
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool QueryUnbiasedInterruptTime(out long ticks);

    private static long AwakeTicks()
    {
        long ticks;
        if (!QueryUnbiasedInterruptTime(out ticks))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return ticks;
    }

    private readonly Func<long> clock;
    private readonly Func<DateTime> local;
    private readonly string activePath, archive, mirror;
    private long baseline, savedTicks;
    private long lastSleep;
    private int unavailable;
    private readonly Func<long> sleepTicks;

    [DllImport("kernel32.dll")]
    private static extern long GetTickCount64();

    private static long SleepTime()
    {
        return GetTickCount64() * TimeSpan.TicksPerMillisecond - AwakeTicks();
    }

    // Each condition clears independently, e.g. resume while still disconnected.
    public const int Suspended = 1, Disconnected = 2, Locked = 4;

    public void SetUnavailable(int reason, bool active)
    {
        int next = active ? unavailable | reason : unavailable & ~reason;
        if (next == unavailable) return;
        Checkpoint();
        unavailable = next;
        if (!Running || Active.Complete) return;
        if (ChangeTracking(Active, unavailable != 0)) Commit(Active);
    }

    private static bool ChangeTracking(Session session, bool offline)
    {
        if (session.Offline == offline) return false;
        if (offline && session.Distracted) session.Add(Activity.Return);
        session.Offline = offline;
        session.Add(offline ? Activity.Offline : Activity.Recovery);
        return true;
    }
    public Session Active { get; private set; }
    public bool Recovered { get; private set; }
    public event Action Reached;
    public event Action<string> Alert;
    public Tracker Master {get;private set;}
    readonly bool master;
    public int Threshold=2;

    public Tracker(string folder) : this(folder, AwakeTicks, () => DateTime.Now, false, SleepTime) {}

    internal Tracker(string folder, Func<long> clock, Func<DateTime> local,bool isMaster=false, Func<long> sleep=null)
    {
        master=isMaster;
        sleepTicks = sleep ?? (() => 0);
        lastSleep = sleepTicks();
        if(!master)Master=new Tracker(Path.Combine(folder,"master"),clock,local,true);
        this.clock = clock;
        this.local = local;
        activePath = Path.Combine(folder, "active.xml");
        archive = Path.Combine(folder, "sessions");
        Directory.CreateDirectory(archive);
        mirror=Path.Combine(folder,"master-checkpoint.xml");
        try{Active=Disk.Load<Session>(activePath);}
        catch(InvalidOperationException){if(!File.Exists(mirror))throw;}
        if(Active==null && File.Exists(mirror)){
            var backup=Disk.Load<Session>(mirror);
            if(!File.Exists(FileFor(backup))){
                Active=backup;
                Disk.Save(activePath,Active);
            }
        }
        if (Active == null) return;
        if (Active.End != default(DateTime)) Archive();
        else if(Active.FixedRun){
            savedTicks=Active.ElapsedTicks;
            baseline=clock()-savedTicks;
            Tick(true);
            if(Active.Complete)Finish();
        }
        else Recovered = true;
    }

    private string FileFor(Session s)
    {
        return Path.Combine(archive, Guid.ParseExact(s.Id, "N").ToString("N") + ".xml");
    }

    private void Archive()
    {
        // Atomic rename. A crash after the End write is finalized at next startup.
        File.Move(activePath, FileFor(Active));
        Active = null;
        Recovered = false;
    }

    private void Commit(Session s)
    {
        bool notify = !s.Notified && s.TargetTicks > 0 && s.Elapsed >= s.Target;
        if (notify) s.Add(Activity.Target);
        Disk.Save(activePath, s);
        if(s.FixedRun)Disk.Save(mirror,s);
        savedTicks = s.ElapsedTicks;
        Active = s;
        if (notify && !s.Offline && Reached != null) Reached();
    }

    public void Start(TimeSpan target,Rhythm plan=null,bool fixedRun=false)
    {
        if (Active != null) return;
        if (target < TimeSpan.Zero) throw new ArgumentOutOfRangeException("target");
        if(plan!=null && !plan.Valid())throw new ArgumentException("Invalid rhythm");
        baseline = clock();
        lastSleep = sleepTicks();
        DateTime now = local();
        Session s = new Session {
            Id = Guid.NewGuid().ToString("N"), Start = now, LastSample = now,
            Name = "Focus " + now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            Plan=plan, TargetTicks = plan==null?target.Ticks:0
        };
        if(fixedRun){
            if(plan==null||plan.MealRound!=0)throw new ArgumentException("Master needs a regular plan");
            s.MasterStartUtc=now.ToUniversalTime();
            s.MasterEndUtc=s.MasterStartUtc.AddTicks(plan.Total);
            s.Name="Master "+now.ToString("yyyy-MM-dd HH:mm");
        }
        s.Add(Activity.Start);
        if (unavailable != 0) ChangeTracking(s, true);
        Commit(s);
    }

    public void StartMaster(Rhythm plan){
        if(Active!=null)return;
        Start(TimeSpan.Zero,new Rhythm{Rounds=plan.Rounds,Work=plan.Work,Rest=plan.Rest,Meal=plan.Meal},true);
    }

    public string MealShortcut(){
        Tick();
        var s=Active;
        if(s==null||!s.FixedRun)return "Start master first.";
        if(s.MealUsed>0)return "Meal already used this run.";
        if(!s.Resting)return "Use the meal shortcut during a break.";
        if(s.Stage/2+1>=s.Plan.Rounds)return "Final break · no next block to shorten.";
        if(s.Plan.Meal<=s.Plan.Rest||s.Plan.Meal>=s.Plan.Work+s.Plan.Rest)return "Set a longer meal that fits the cycle in Plan.";
        s=s.Copy();s.MealUsed=s.Stage/2+1;s.Add(Activity.Meal);Commit(s);
        return "Meal · "+s.Plan.Meal+" min total. Next focus · "+(s.Plan.Work+s.Plan.Rest-s.Plan.Meal)+" min.";
    }

    public void Resume()
    {
        if (!Recovered) return;
        Session s = Active.Copy();
        baseline = clock() - s.ElapsedTicks;
        lastSleep = sleepTicks();
        s.Offline = false;
        s.LastSample = local();
        s.Add(Activity.Recovery);
        if (unavailable != 0) ChangeTracking(s, true);
        Commit(s);
        Recovered = false;
    }

    private bool Running
    {
        get { return Active != null && !Recovered && Active.End == default(DateTime); }
    }

    public void Tick(){Tick(false);}
    private void Tick(bool restarting)
    {
        if (!Running) return;
        var s=Active;
        if(s.Complete)return;
        long now=clock()-baseline;
        DateTime wall=local();
        long before=s.ElapsedTicks,plannedBefore=s.Planned;
        long sleep = sleepTicks();
        long slept = sleep - lastSleep;
        lastSleep = sleep;
        bool resumed = slept > TimeSpan.TicksPerMillisecond * 100;
        bool offline = restarting || resumed || unavailable != 0 || s.Offline;
        if (resumed && !s.FixedRun) {
            baseline -= slept;
            now += slept;
        }
        if(s.FixedRun){
            long absolute=(wall.ToUniversalTime()-s.MasterStartUtc).Ticks;
            offline |= absolute-now>TimeSpan.TicksPerSecond*2;
            now=Math.Max(before,absolute);
            baseline=clock()-now;
            wall=s.MasterStartUtc.AddTicks(now).ToLocalTime();
        }
        bool changed = offline && now > before && ChangeTracking(s, true);
        string note=null;
        if(!s.FixedRun && Math.Abs((wall-s.LastSample).Ticks-(now-s.ElapsedTicks))>TimeSpan.TicksPerSecond*2){
            s.LastSample=s.FixedRun?s.MasterStartUtc.AddTicks(s.ElapsedTicks).ToLocalTime():wall.AddTicks(s.ElapsedTicks-now);
            s.Add(Activity.Gap);
            changed=true;
        }
        long end=s.Plan==null?now:Math.Min(now,s.Plan.Total);
        while(s.Plan!=null && s.Boundary<=end && s.Boundary<s.Plan.Total){
            s.ElapsedTicks=s.Boundary;
            s.LastSample=s.FixedRun?s.MasterStartUtc.AddTicks(s.ElapsedTicks).ToLocalTime():wall.AddTicks(s.ElapsedTicks-now);
            if(s.Distracted)s.Add(Activity.Return);
            s.Add(s.Resting?Activity.Work:Activity.Rest);
            changed=true;
            note=s.Resting?(s.Plan.MealRound==s.Stage/2+1?"Meal break":"Break")+" · "+(s.Boundary-s.ElapsedTicks)/TimeSpan.TicksPerMinute+" min. Step away and recharge.":
                "Round "+(s.Stage/2+1)+" of "+s.Plan.Rounds+" · Choose one thing to finish.";
        }
        long interval=(master?10:5)*TimeSpan.TicksPerMinute;
        long since=master?0:s.AwaySince??end;
        bool remind=(master||s.Distracted) && (end-since)/interval>(s.ElapsedTicks-since)/interval;
        s.ElapsedTicks=end;
        s.LastSample=s.FixedRun?s.MasterStartUtc.AddTicks(end).ToLocalTime():wall.AddTicks(end-now);
        if(offline && end>before){
            s.UntrackedTicks+=end-before-(s.Planned-plannedBefore);
            changed |= ChangeTracking(s, unavailable != 0 || s.Complete);
            note=null;
        }
        if(s.FixedRun && !offline && !s.Complete && end/(10*TimeSpan.TicksPerMinute)>before/(10*TimeSpan.TicksPerMinute)){
            s.Add(Activity.CheckIn);
            changed=true;
            note=(note==null?"":note+"\n")+"Master · "+(long)s.Elapsed.TotalMinutes+" / "+s.Plan.Total/TimeSpan.TicksPerMinute+" min · "+(int)s.Focus.TotalMinutes+" focused";
        }
        if(remind){
            s.Add(master?Activity.CheckIn:Activity.Reminder);
            note=(note==null?"":note+"\n")+(master?"Master · "+(long)s.Elapsed.TotalMinutes+" min":"Away for "+(int)s.CurrentBreak.TotalMinutes+" min. Ready to come back?");
            changed=true;
        }
        if(changed || s.Complete || (!s.Notified && s.TargetTicks>0 && s.Elapsed>=s.Target) ||
           end-savedTicks>=TimeSpan.TicksPerSecond*5)Commit(s);
        if(note!=null && !s.Complete && Alert!=null)Alert(note);
    }

    public void Checkpoint()
    {
        Tick();
        if (Running && Active.ElapsedTicks != savedTicks) Commit(Active);
    }

    public void Wander()
    {
        if (!Running || Active.Distracted) return;
        Tick();
        if(Active.Resting || Active.Offline)return;
        Session s = Active.Copy();
        s.Add(Activity.Wander);
        Commit(s);
    }

    public void Toggle()
    {
        if (!Running) return;
        Tick();
        if(Active.Resting || Active.Offline)return;
        Session s = Active.Copy();
        if (s.Distracted)
        {
            s.Add(Activity.Return);
            s.Add(Activity.FocusResumed);
        }
        else s.Add(Activity.Leave);
        Commit(s);
    }

    public void Undo()
    {
        if (!Running) return;
        Tick();
        if(Active.Resting || Active.Offline)return;
        Session s = Active.Copy();
        if (s.UndoLast()) Commit(s);
    }

    public Session Finish()
    {
        if (Active == null) return null;
        Tick();
        Session s = Active.Copy();
        if(s.FixedRun&&!s.Complete)return null;
        if (s.End == default(DateTime))
        {
            if (s.Distracted) s.Add(Activity.Return);
            s.Add(Activity.End);
            Commit(s);
        }
        Archive();
        return s;
    }

    public void Rename(Session s, string name)
    {
        name = Disk.CleanText(name);
        if (s == null || s.End == default(DateTime) || name.Length == 0) return;
        Session copy = s.Copy();
        copy.Name = name;
        Disk.Save(FileFor(copy), copy);
        s.Name = copy.Name;
    }

    public IEnumerable<Session> Records(){
        if(Active!=null)yield return Active;
        foreach(var s in History())yield return s;
    }

    public IEnumerable<Session> History()
    {
        return Directory.EnumerateFiles(archive, "*.xml")
            .Select(path => Disk.Load<Session>(path)).OrderByDescending(s => s.Start);
    }
}
