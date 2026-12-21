using System;
using System.Collections.Generic;
using System.Globalization;
#if !LOGIC
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
#endif

public class DayMark
{
    public DateTime Date;
    public int Value;
}

public sealed class DaySummary
{
    public int Positive, Negative, Total, Elapsed, Duration;
    public int Unmarked { get { return Total - Positive - Negative; } }
    public int Remaining { get { return Duration - Elapsed; } }
}

// Only one offset per month. The visual tree contains just the viewport and a small buffer.
public sealed class CalendarRange
{
    public const int Columns = 4, RowHeight = 54, Header = 26;
    public readonly DateTime Start, End;
    public readonly int Count;
    readonly int[] offsets;
    public int Months { get { return offsets.Length - 1; } }
    public int Height { get { return offsets[Months]; } }
    public static DateTime First(DateTime day) { return new DateTime(day.Year, day.Month, 1); }
    public CalendarRange(DateTime start, DateTime end)
    {
        Start = start.Date;
        End = end.Date;
        Count = Math.Max(0, (End - Start).Days + 1);
        int months = Count == 0 ? 0 : (End.Year - Start.Year) * 12 + End.Month - Start.Month + 1;
        offsets = new int[months + 1];
        for (int i=0; i<months; i++)
            offsets[i+1] = offsets[i] + Header + RowHeight * ((Length(i) + Columns - 1) / Columns);
    }
    public DateTime Begin(int i) { return i == 0 ? Start : First(Start).AddMonths(i); }
    public int Length(int i)
    {
        DateTime first = Begin(i);
        int last = i == Months - 1 ? End.Day : DateTime.DaysInMonth(first.Year,first.Month);
        return last - first.Day + 1;
    }
    public int Offset(int i) { return offsets[i]; }
    public int MonthAt(int pixel)
    {
        int index = Array.BinarySearch(offsets, Math.Max(0,pixel));
        return Math.Min(Months - 1, index >= 0 ? index : ~index - 1);
    }
    public int Top(DateTime day)
    {
        if (Count == 0 || day.Date < Start) return 0;
        if (day.Date > End) return Height;
        int i = (day.Year-Start.Year)*12 + day.Month-Start.Month;
        return offsets[i] + Header + (day.Day-Begin(i).Day)/Columns * RowHeight;
    }
}

// The date and time describe a local wall-clock target, even when changing time zones.
public class DeadlineData
{
    public string Name;
    public DateTime? Start;
    public bool SuggestedStart;

    public static DeadlineData Load(string path, DateTime today)
    {
        var item = Disk.Load<DeadlineData>(path);
        if (item == null || String.IsNullOrEmpty(item.Name)) return null;
        if (!item.Start.HasValue)
        {
            // Older versions never stored a start. File creation can also reflect a copy or reset.
            var created = System.IO.File.GetCreationTime(path).Date;
            item.Start = created <= today.Date ? created : today.Date;
            if (item.Start.Value > item.Local.Date) item.Start = item.Local.Date;
            item.SuggestedStart = true;
            string backup = path + ".pre-range";
            if (!System.IO.File.Exists(backup)) System.IO.File.Copy(path, backup);
            Disk.Save(path, item);
        }
        return item;
    }

    public static DeadlineData SaveEvent(string path, DeadlineData previous, string name, DateTime local, DateTime today, DateTime? confirmed)
    {
        var start = previous == null ? today.Date : previous.Start.Value.Date;
        if (previous != null && previous.SuggestedStart && confirmed.HasValue) start = confirmed.Value.Date;
        if (start > today.Date || start > local.Date) throw new ArgumentOutOfRangeException("start");
        var result = new DeadlineData {Name=Disk.CleanText(name), Local=local, Start=start};
        if (previous != null) result.Marks = previous.Marks;
        Disk.Save(path, result);
        return result;
    }

    public DaySummary Summary(DateTime today)
    {
        var result = new DaySummary();
        if (!Start.HasValue) return result;
        DateTime first = Start.Value.Date, last = Local.Date;
        today = today.Date;
        result.Duration = Math.Max(0,(last-first).Days);
        result.Elapsed = Math.Max(0,Math.Min(result.Duration,(today-first).Days));
        result.Total = Math.Max(0,Math.Min(result.Duration+1,(today-first).Days));
        foreach (var m in Marks)
        {
            var date = m.Date.Date;
            if (date < first || date > last || date > today || m.Value == 0) continue;
            if (date == today) result.Total++;
            if (m.Value > 0) result.Positive++; else result.Negative++;
        }
        return result;
    }
    public DateTime Local;
    public List<DayMark> Marks = new List<DayMark>();

    public int DaysLeft(DateTime date) { return (Local.Date - date.Date).Days; }

    public static bool TryTarget(string date, string time, out DateTime local, out string error)
    {
        DateTime parsed;
        error = "Use a valid date in yyyy-MM-dd format.";
        if (!DateTime.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out local)) return false;
        error = "Use 24-hour time, for example 17:30.";
        if (!DateTime.TryParseExact(String.IsNullOrWhiteSpace(time) ? "00:00" : time.Trim(), "H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)) return false;
        local = local.Date + parsed.TimeOfDay;
        error = "This time is skipped by daylight saving.";
        if (TimeZoneInfo.Local.IsInvalidTime(local)) return false;
        error = "";
        return true;
    }

    public long SecondsLeft(DateTimeOffset now)
    {
        var wall = DateTime.SpecifyKind(Local, DateTimeKind.Unspecified);
        // A time-zone change can make an existing target fall in the DST gap.
        while (TimeZoneInfo.Local.IsInvalidTime(wall)) wall = wall.AddMinutes(1);
        return Math.Max(0L, (long)Math.Ceiling((new DateTimeOffset(wall) - now).TotalSeconds));
    }

    public int Mark(DateTime date)
    {
        var mark = Marks.Find(m => m.Date == date.Date);
        return mark == null ? 0 : mark.Value;
    }

    public void Cycle(DateTime date, DateTime today)
    {
        if (date.Date > today.Date || date.Date > Local.Date || (Start.HasValue && date.Date < Start.Value.Date)) return;
        var value = Mark(date);
        if (value == 0) Marks.Add(new DayMark { Date = date.Date, Value = 1 });
        else if (value == 1) Marks.Find(m => m.Date == date.Date).Value = -1;
        else Marks.RemoveAll(m => m.Date == date.Date);
    }

    public static string Countdown(long seconds)
    {
        return seconds <= 0 ? "Completed" : String.Format("{0:00} : {1:00} : {2:00} : {3:00}",
            seconds / 86400, seconds / 3600 % 24, seconds / 60 % 60, seconds % 60);
    }
}

#if !LOGIC
public class Deadline : Widget
{
    const int Narrow = 314, Wide = 420, FullHeight = 512, ViewHeight = 236;
    readonly string path = System.IO.Path.Combine(Disk.Root, "deadline.xml");
    DeadlineData data;
    CalendarRange range;
    DateTime today = DateTime.Today;
    readonly TextBlock title = UI.Label("", 14), brief = UI.Label("", 13, true);
    readonly TextBlock clock = UI.Label("", 21), legend = UI.Label("", 11, true);
    readonly TextBlock units=UI.Label("DAYS   /   HRS   /   MIN   /   SEC",11,true);
    readonly TextBlock positive = UI.Label("",13), negative = UI.Label("",13), unmarked = UI.Label("",13);
    readonly TextBlock progress = UI.Label("",12,true), remaining = UI.Label("",12,true);
    readonly Grid bar = new Grid { Height=6, Margin=new Thickness(0,6,0,6) };
    readonly StackPanel calendar = new StackPanel {Visibility=Visibility.Collapsed};
    readonly Canvas plane = new Canvas { Background=Brushes.Transparent };
    readonly ScrollViewer scroll = new ScrollViewer {
        Height=ViewHeight, VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled, CanContentScroll=false
    };
    readonly Dictionary<int,FrameworkElement> rows = new Dictionary<int,FrameworkElement>();
    readonly Button expand, goToday, goStart, goEnd;
    readonly TextBlock hint = UI.Label("",11,true);
    static readonly Brush Green=UI.Brush("#76C498");
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;

    readonly TextBlock cue=UI.Label("",12);
    readonly ProgressBar journey=new ProgressBar{Height=5,Maximum=1,BorderThickness=new Thickness(0),Background=UI.Brush("#34343B"),Foreground=UI.Brush("#9CAFFF")};
    protected override bool DesktopOnly {get{return true;}}
    protected override void RestorePanel(bool collapsed){if(data!=null&&!collapsed&&!Pinned)ToggleCalendar();}
    public Deadline() : base("Deadline", Narrow, 60, 124, false)
    {
        data = DeadlineData.Load(path,today);
        Title = "Aware  /  Deadline";
        title.FontWeight = FontWeights.SemiBold;
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        brief.Margin = new Thickness(6,0,8,0);
        var header = new DockPanel { Height = 34 };
        expand = UI.Button("+", ToggleCalendar);
        expand.Width = 34;
        foreach (FrameworkElement item in new FrameworkElement[] {expand, UI.Button("Edit", Edit), brief})
        {
            DockPanel.SetDock(item, Dock.Right);
            header.Children.Add(item);
        }
        header.Children.Add(title);
        Body.Children.Add(header);
        clock.FontFamily = new FontFamily("Consolas");
        clock.Margin = new Thickness(0,16,0,4);
        units.Margin=new Thickness(8,0,0,2);
        units.Visibility=Visibility.Collapsed;
        Body.Children.Add(UI.Row(clock,units));
        Body.Children.Add(legend);
        Body.Children.Add(calendar);
        positive.Foreground = Green;
        var fractions = new UniformGrid {Rows=1,Height=24};
        fractions.Children.Add(positive); fractions.Children.Add(negative); fractions.Children.Add(unmarked);
        negative.TextAlignment=TextAlignment.Center; unmarked.TextAlignment=TextAlignment.Right;
        calendar.Children.Add(fractions);
        foreach(var color in new[]{Green,UI.Brush("#C2C2C6"),UI.Brush("#48484D")})
        {
            bar.ColumnDefinitions.Add(new ColumnDefinition());
            var part=new Border{Background=color};
            Grid.SetColumn(part,bar.Children.Count);bar.Children.Add(part);
        }
        calendar.Children.Add(bar);
        var line=new DockPanel{Height=18};
        DockPanel.SetDock(remaining,Dock.Right);line.Children.Add(remaining);line.Children.Add(progress);
        calendar.Children.Add(line);
        journey.Margin=new Thickness(0,6,0,6);
        calendar.Children.Add(journey);
        cue.Foreground=UI.Brush("#BCC9FF");
        calendar.Children.Add(cue);
        goStart=UI.Button("Start",()=>Jump(range.Start));
        goToday=UI.Button("Today",()=>Jump(today));
        goEnd=UI.Button("Deadline",()=>Jump(range.End));
        var nav=UI.Row(goStart,goToday,goEnd);
        nav.Margin=new Thickness(0,10,0,4);
        calendar.Children.Add(nav);
        scroll.Content=plane;
        scroll.ScrollChanged+=delegate{Paint();};
        scroll.SizeChanged+=delegate{Paint();};
        scroll.Resources[typeof(ScrollBar)]=System.Windows.Markup.XamlReader.Parse(
            @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
              <Setter Property='Width' Value='12'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
              <Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
              <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
              <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Margin='4,0,1,0' Background='#77777C' CornerRadius='3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
              <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
              </Track></ControlTemplate></Setter.Value></Setter></Style>");
        calendar.Children.Add(scroll);
        hint.Margin=new Thickness(1,9,0,0);
        calendar.Children.Add(hint);
        Refresh();
    }

    void ToggleCalendar()
    {
        if (data == null) { Edit(); if(data==null)return; }
        bool open = !Pinned;
        calendar.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        legend.Visibility=open?Visibility.Collapsed:Visibility.Visible;
        clock.FontSize=open?23:21;
        clock.Margin=open?new Thickness(0,4,0,9):new Thickness(0,16,0,4);
        Width = open ? Wide : Narrow;
        Pin(open ? FullHeight : 0);
        Refresh();
        if(open) Rebuild();
        if(IsVisible)Save();
    }

    public override void Refresh() { RefreshAt(DateTimeOffset.Now); }
    public void RefreshAt(DateTimeOffset now)
    {
        if(today!=now.Date)
        {
            today=now.Date;
            if(Pinned && range!=null) { ClearRows(); UpdateSummary(); Paint(); }
        }
        title.Text=data==null?"Deadline":data.Name;
        title.ToolTip=title.Text;
        expand.Content=Pinned?"−":"+";
        expand.ToolTip=data==null?"Set deadline":Pinned?"Collapse calendar":"Open calendar";
        if(data==null)
        {
            brief.Text="Not set";clock.Text="Set a deadline";legend.Text="Choose a date to start your calendar.";return;
        }
        long s=data.SecondsLeft(now);
        brief.Text=Pinned ? data.Local.ToString("dd MMM yyyy   HH:mm",Inv) :
            s==0?"Completed":s>=86400?(s/86400)+"d "+(s/3600%24)+"h":
            s>=3600?(s/3600)+"h "+(s/60%60)+"m":(s/60)+"m "+(s%60)+"s";
        clock.Text=DeadlineData.Countdown(s);
        units.Visibility=Pinned && s>0 ? Visibility.Visible : Visibility.Collapsed;
        clock.ToolTip="Days : Hours : Minutes : Seconds";
        legend.Text=(s==0?"Target":"DAYS   HRS   MIN   SEC")+"     /     "+data.Local.ToString("dd MMM yyyy  HH:mm",Inv);
    }

    void UpdateSummary()
    {
        var stats=data.Summary(today);
        string denominator="/"+stats.Total;
        positive.Text="Positive   "+stats.Positive+denominator;
        negative.Text="Negative   "+stats.Negative+denominator;
        unmarked.Text="Unmarked   "+stats.Unmarked+denominator;
        int[] parts={stats.Positive,stats.Negative,stats.Unmarked};
        for(int i=0;i<3;i++) bar.ColumnDefinitions[i].Width=new GridLength(parts[i],GridUnitType.Star);
        bar.Background=UI.Brush("#353539");
        progress.Text=stats.Elapsed+" of "+stats.Duration+(stats.Duration==1?" day":" days")+" elapsed";
        remaining.Text=stats.Remaining+(stats.Remaining==1?" day":" days")+" remaining";
        journey.Value=stats.Duration==0?1:(double)stats.Elapsed/stats.Duration;
        cue.Text=journey.Value.ToString("P0")+" through   /   "+(today>range.End?"Review your days":data.Mark(today)>0?"Today counted. Keep it going.":"What would make today a good day?");
        goToday.IsEnabled=today>=range.Start && today<=range.End;
        goStart.ToolTip=range.Start.ToString("dd MMM yyyy",Inv);
        goEnd.ToolTip=range.End.ToString("dd MMM yyyy",Inv);
        hint.Text=data.SuggestedStart?"Start date estimated from the file. Confirm or correct it in Edit.":
            "Click a day to cycle     Positive   →   Negative   →   Unmarked";
    }

    void Rebuild()
    {
        range=new CalendarRange(data.Start.Value,data.Local);
        plane.Height=range.Height;
        plane.VerticalAlignment=VerticalAlignment.Top;
        ClearRows();UpdateSummary();
        Jump(today);
    }
    void Jump(DateTime day)
    {
        double y=range.Top(day);
        double offset=day<=range.Start?0:day>=range.End?range.Height:y-(ViewHeight-CalendarRange.RowHeight)/2;
        offset=Math.Max(0,Math.Min(offset,range.Height-ViewHeight));
        scroll.ScrollToVerticalOffset(offset);
        PaintAt(offset);
    }
    void ClearRows(){plane.Children.Clear();rows.Clear();}
    void Paint(){PaintAt(scroll.VerticalOffset);}
    void PaintAt(double offset)
    {
        if(range==null||!Pinned||range.Count==0)return;
        int low=Math.Max(0,(int)offset-60), high=(int)offset+ViewHeight+60;
        foreach(int key in new List<int>(rows.Keys))
            if(key+CalendarRange.RowHeight<low||key>high){plane.Children.Remove(rows[key]);rows.Remove(key);}
        for(int i=range.MonthAt(low);i<range.Months&&range.Offset(i)<=high;i++)
        {
            int y=range.Offset(i);
            var start=range.Begin(i);
            if(y+CalendarRange.Header>=low&&!rows.ContainsKey(y))
            {
                var heading=UI.Label(start.ToString("MMMM yyyy",Inv),12,true);
                heading.Margin=new Thickness(2,0,10,0);
                var separator=new DockPanel{Height=CalendarRange.Header,Width=372};
                separator.Children.Add(heading);
                separator.Children.Add(new Border{Height=1,Background=UI.Brush("#36363B"),VerticalAlignment=VerticalAlignment.Center});
                Place(y,separator);
            }
            y+=CalendarRange.Header;
            int count=range.Length(i);
            for(int k=0;k<count && y<=high;k+=CalendarRange.Columns,y+=CalendarRange.RowHeight)
            {
                if(y+CalendarRange.RowHeight<low||rows.ContainsKey(y))continue;
                var row=UI.Row();
                for(int col=0;col<CalendarRange.Columns&&k+col<count;col++)
                    row.Children.Add(Cell(start.AddDays(k+col)));
                Place(y,row);
            }
        }
    }
    void Place(int top,FrameworkElement item)
    {
        Canvas.SetTop(item,top); rows.Add(top,item);plane.Children.Add(item);
    }
    Button Cell(DateTime date)
    {
        bool current = date == today, final = date == range.End, future = date > today;
        int left = data.DaysLeft(date);
        int mark = data.Mark(date);
        var day = UI.Label(date.ToString("dd MMM",Inv),current?15:12);
        day.FontWeight = current || final ? FontWeights.Bold : FontWeights.Normal;
        var value = UI.Label(left+(left==1?" day left":" days left"),left>=100000?9:11);
        day.TextAlignment=value.TextAlignment=TextAlignment.Center;
        if(mark<0)day.TextDecorations=value.TextDecorations=TextDecorations.Strikethrough;
        if(future)day.Foreground=value.Foreground=UI.Brush(final?"#BBBBBF":"#99999E");
        var box=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        box.Children.Add(day);box.Children.Add(value);
        Button cell=null;
        cell=UI.Button("",delegate{
            if(date>DateTime.Today)return;
            bool focus=cell.IsKeyboardFocused;
            data.Cycle(date,DateTime.Today);
            Disk.Save(path,data);
            UpdateSummary();
            var row=cell.Parent as StackPanel;
            if(row==null)return;
            int index=row.Children.IndexOf(cell);
            var replacement=Cell(date);
            row.Children.RemoveAt(index);row.Children.Insert(index,replacement);
            if(focus)replacement.Focus();
        });
        cell.Tag=date;
        cell.Padding=new Thickness(0);
        cell.Margin=new Thickness(current?1:3);
        cell.Width=current?91:87;cell.Height=current?52:48;
        cell.Background=mark>0?UI.Brush("#2C6045"):future?UI.Brush("#232326"):current?UI.Brush("#323C60"):UI.Brush("#303033");
        var frame=new Border{Width=cell.Width,Height=cell.Height,CornerRadius=new CornerRadius(5),Child=box,
            BorderBrush=current?UI.Brush("#ACBDFF"):UI.Brush("#929298"),
            BorderThickness=current?new Thickness(2):final?new Thickness(1):new Thickness(0)};
        if(final)
        {
            frame.Child=null;var layers=new Grid();layers.Children.Add(box);
            layers.Children.Add(new Border{Background=UI.Ink,Width=28,Height=3,VerticalAlignment=VerticalAlignment.Top});
            frame.Child=layers;
        }
        cell.Content=frame;
        cell.ToolTip=date.ToLongDateString()+(final?"   /   Deadline":"")+(current?"   /   Today":"")+
            (future?"   /   Future":mark>0?"   /   Positive":mark<0?"   /   Negative":"   /   Unmarked");
        System.Windows.Automation.AutomationProperties.SetName(cell,cell.ToolTip+", "+value.Text);
        if(future){cell.Focusable=false;cell.IsTabStop=false;cell.IsHitTestVisible=false;}
        return cell;
    }
    sealed class DateField : StackPanel
    {
        public readonly TextBox Input = new TextBox { Width = 190 };
        readonly UniformGrid grid = new UniformGrid { Columns = 7 };
        readonly TextBlock caption = UI.Label("");
        readonly StackPanel picker = new StackPanel { Visibility = Visibility.Collapsed };
        DateTime first;
        static string Iso(DateTime day) { return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public DateField(DateTime initial)
        {
            Input.Text = Iso(initial);
            Input.Margin = new Thickness(0, 0, 6, 0);
            first = CalendarRange.First(initial);
            Children.Add(UI.Row(Input, UI.Button("Calendar", delegate {
                if (picker.IsVisible) { picker.Visibility = Visibility.Collapsed; return; }
                DateTime selected;
                if (DateTime.TryParseExact(Input.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out selected))
                    first = CalendarRange.First(selected);
                Draw();
                picker.Visibility = Visibility.Visible;
            })));
            Children.Add(picker);
            caption.Width = 160;
            picker.Children.Add(UI.Row(caption, UI.Button("<", delegate {
                if (first > DateTime.MinValue) { first = first.AddMonths(-1); Draw(); }
            }), UI.Button("Today", delegate { Select(DateTime.Today); }), UI.Button(">", delegate {
                if (first < new DateTime(9999,12,1)) { first = first.AddMonths(1); Draw(); }
            })));
            picker.Children.Add(grid);
        }
        void Select(DateTime date)
        {
            Input.Text = Iso(date);
            picker.Visibility = Visibility.Collapsed;
            Input.Focus();
        }
        void Draw()
        {
            caption.Text = first.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            grid.Children.Clear();
            foreach (var key in "Mo Tu We Th Fr Sa Su".Split(' '))
            {
                var label = UI.Label(key, 11, true);
                label.TextAlignment = TextAlignment.Center;
                grid.Children.Add(label);
            }
            for (int i = 0; i < ((int)first.DayOfWeek + 6) % 7; i++) grid.Children.Add(new Border());
            for (int i = 0; i < DateTime.DaysInMonth(first.Year, first.Month); i++)
            {
                var day = first.AddDays(i);
                var button = UI.Button(day.Day.ToString(), delegate { Select(day); });
                button.Padding = new Thickness(2,4,2,4);
                if (Input.Text.Trim() == Iso(day)) { button.Background = UI.Ink; button.Foreground = UI.Back; }
                grid.Children.Add(button);
            }
        }
    }

    void Edit()
    {
        bool wasEmpty=data==null;
        var panel = new StackPanel();
        var window = UI.Dialog("Deadline", 370, panel);
        var name = new TextBox { Text = data == null ? "" : data.Name, MaxLength = 120 };
        var date = new DateField(data == null ? DateTime.Today.AddDays(7) : data.Local.Date);
        DateField start = data != null && data.SuggestedStart ? new DateField(data.Start.Value) : null;
        var time = new TextBox { Text = data == null ? "" : data.Local.ToString("HH:mm", CultureInfo.InvariantCulture) };
        foreach (var pair in new Dictionary<string, FrameworkElement> {
            {"Event name", name}, {"Local target date   /   yyyy-MM-dd", date}, {"Time   /   HH:mm   (blank means midnight)", time} })
        {
            var label = UI.Label(pair.Key, 13, true);
            label.Margin = new Thickness(0,8,0,6);
            panel.Children.Add(label);
            panel.Children.Add(pair.Value);
        }
        var startNote=UI.Label(start!=null ? "Confirm original start   /   estimated from file" :
            data==null ? "Starts today, "+DateTime.Today.ToString("dd MMM yyyy",Inv) :
            "Started "+data.Start.Value.ToString("dd MMM yyyy",Inv),12,true);
        startNote.Margin=new Thickness(0,12,0,6);
        panel.Children.Add(startNote);
        if(start!=null)panel.Children.Add(start);
        var error = UI.Label("", 12);
        error.TextWrapping=TextWrapping.Wrap;
        error.Margin = new Thickness(0,10,0,10);
        panel.Children.Add(error);
        var save = UI.Button("Save", delegate {
            name.Text = Disk.CleanText(name.Text);
            if (String.IsNullOrWhiteSpace(name.Text)) { error.Text = "Enter an event name."; return; }
            DateTime local;
            string problem;
            if (!DeadlineData.TryTarget(date.Input.Text, time.Text, out local, out problem)) { error.Text = problem; return; }
            DateTime first = data==null?DateTime.Today:data.Start.Value;
            if(start!=null&&!DateTime.TryParseExact(start.Input.Text.Trim(),"yyyy-MM-dd",Inv,DateTimeStyles.None,out first))
            { error.Text="Select a valid start date.";return; }
            if(first>DateTime.Today||first>local.Date)
            { error.Text="Start must be on or before today and the deadline.";return; }
            data=DeadlineData.SaveEvent(path,data,name.Text,local,DateTime.Today,first);
            window.Close();
        });
        save.IsDefault = true;
        var cancel = UI.Button("Cancel", window.Close);
        cancel.IsCancel = true;
        var actions = UI.Row(save, cancel);
        if (data != null) actions.Children.Add(UI.Button("Reset", delegate {
            if (MessageBox.Show(window, "Reset this countdown? The current deadline and evaluations will be archived locally.", "Reset deadline", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            var folder = System.IO.Path.Combine(Disk.Root,"deadline-archive");
            var archive = DateTime.Now.ToString("yyyyMMdd-HHmmss",Inv)+"-"+Guid.NewGuid().ToString("N")+".xml";
            Disk.Save(System.IO.Path.Combine(folder,archive),data);
            Disk.Save(path, new DeadlineData());
            if (Pinned) ToggleCalendar();
            data = null;
            ClearRows();
            range = null;
            window.Close();
        }));
        panel.Children.Add(actions);
        window.Loaded += delegate { name.Focus(); name.SelectAll(); };
        window.ShowDialog();
        if (Pinned && data != null) Rebuild();
        else if(data!=null && calendar.Visibility==Visibility.Collapsed && wasEmpty) ToggleCalendar();
        Refresh();
    }
}
#endif
