using System;
using System.Windows.Forms;

internal sealed class RecordMonthFilter : CheckBox
{
    private readonly Timer timer = new Timer { Interval = 1000 };
    public DateTime Month { get; private set; }
    public event EventHandler ViewChanged;

    public RecordMonthFilter()
    {
        Name = "AllRecordMonths";
        Text = "显示所有月份";
        Month = WorkClock.MonthStart(DateTime.Today);
        CheckedChanged += delegate { if (ViewChanged != null) ViewChanged(this, EventArgs.Empty); };
        timer.Tick += delegate
        {
            DateTime month = WorkClock.MonthStart(DateTime.Today);
            if (month == Month) return;
            Month = month;
            if (ViewChanged != null) ViewChanged(this, EventArgs.Empty);
        };
        timer.Start();
    }

    // 半开区间：跨月请假计入所覆盖月份，恰好在月初结束不占本月。
    public bool Includes(DateTime start, DateTime end)
    {
        return Checked || (start < Month.AddMonths(1) && end > Month);
    }

    public bool Includes(DateTime day) { return Checked || WorkClock.MonthStart(day) == Month; }

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}
