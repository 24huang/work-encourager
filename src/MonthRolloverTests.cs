using System;
using System.Windows.Forms;

public static class MonthRolloverTests
{
    public static void Run(Action<bool, string> check)
    {
        DateTime oldMonth = new DateTime(2026, 3, 1), newMonth = oldMonth.AddMonths(1);
        DateTime saturday = new DateTime(2026, 3, 7);
        Settings before = new Settings { WorkMode = 0, SingleRest = 0, MonthlySalary = 8800,
            ManualDays = true, ManualMonth = "2026-03", Days = 22, PetEnabled = false, DailySummaryEnabled = false };
        before.Absences.Add(new AbsenceEntry { From = saturday.AddHours(9), Until = saturday.AddHours(10), PayPercent = 0 });
        before.OvertimeEntries.Add(new OvertimeEntry { Start = new DateTime(2026, 3, 10, 18, 0, 0), Minutes = 120, HourlyRate = 50 });
        LedgerReport original = MonthlyLedger.Build(before, oldMonth, newMonth);
        Settings changed = before.Copy();
        changed.WorkMode = 1; changed.End = "21:00"; changed.BreakStart = "12:30"; changed.BreakEnd = "14:00";
        changed.ManualDays = false; changed.ManualMonth = "2026-04";
        changed.PreserveEarlierSchedule(before, newMonth.AddDays(1));
        changed.Validate();
        LedgerReport past = MonthlyLedger.Build(changed, oldMonth, newMonth.AddDays(1));
        check(past.Rows[6].Status == "工作日" && past.Rows[6].Settlement.AutoMinutes == 60 && past.NormalSum == original.NormalSum
            && past.LeaveSeconds == 3600 && past.OvertimeMinutes == 120, "Weekend-off change preserves earlier Saturday leave and its historical normal pay and offset");
        Snapshot fresh = WorkClock.At(changed, newMonth.AddHours(8));
        check(fresh.Absence.MonthElapsedSeconds == 0 && fresh.Overtime.MonthMinutes == 0 && fresh.Overtime.MonthUsedMinutes == 0
            && fresh.Absence.MonthLoss == 0 && fresh.Overtime.BalanceMinutes == 60 && fresh.Overtime.BalanceValue == 50,
            "Month rollover resets leave and overtime totals and retains unused credit at recorded value");
        changed.Absences.Add(new AbsenceEntry { From = newMonth.AddHours(9), Until = newMonth.AddHours(10), PayPercent = 0 });
        Snapshot spent = WorkClock.At(changed, newMonth.AddHours(10));
        check(spent.Total == 37800 && spent.Overtime.MonthMinutes == 0 && spent.Overtime.MonthUsedMinutes == 60
            && spent.Absence.UsedToday == 60 && spent.Overtime.BalanceMinutes == 0,
            "The new schedule counts 10.5 hours and carried credit offsets this month's leave one-to-one");
        Storage.Save(changed);
        Settings restored = Storage.Load();
        check(restored.ScheduleHistory.Count == 1 && restored.Absences.Count == 2 && restored.OvertimeEntries.Count == 1
            && WorkClock.IsWorkingDay(restored, saturday) && !WorkClock.IsWorkingDay(restored, new DateTime(2026, 4, 4)),
            "Saved settings keep both schedules and all records after restart");
        restored.End = "20:30"; restored.PreserveEarlierSchedule(changed, newMonth.AddDays(5));
        check(restored.ScheduleHistory.Count == 1 && restored.ScheduleAt(saturday).End == "18:00",
            "A second same-month edit retains the original prior-month schedule");
        Settings may = restored.Copy(); may.End = "18:30"; may.PreserveEarlierSchedule(restored, newMonth.AddMonths(1));
        check(may.ScheduleHistory.Count == 2 && may.ScheduleAt(saturday).End == "18:00" && may.ScheduleAt(newMonth).End == "20:30",
            "Later schedule changes preserve successive closed months");

        DateTime thisMonth = WorkClock.MonthStart(DateTime.Today), priorMonth = thisMonth.AddMonths(-1);
        DateTime pastSaturday = priorMonth.AddDays((6 - (int)priorMonth.DayOfWeek + 7) % 7);
        DateTime workday = thisMonth; if (workday.DayOfWeek == DayOfWeek.Sunday) workday = workday.AddDays(1);
        Settings ui = new Settings { WorkMode = 0, SingleRest = 0, MonthlySalary = 8800, PetEnabled = false, DailySummaryEnabled = false };
        ui.Absences.Add(new AbsenceEntry { From = pastSaturday.AddHours(9), Until = pastSaturday.AddHours(10), PayPercent = 0, UseTimeOff = false });
        ui.Absences.Add(new AbsenceEntry { From = workday.AddHours(9), Until = workday.AddHours(10), PayPercent = 0, UseTimeOff = false });
        using (AbsenceForm form = new AbsenceForm(ui))
        {
            form.Opacity = 0; form.Show(); Application.DoEvents();
            ListBox list = (ListBox)form.Controls["AbsenceEntries"];
            CheckBox all = (CheckBox)form.Controls["AllRecordMonths"];
            check(list.Items.Count == 1 && list.Items[0].ToString().Contains(workday.ToString("yyyy-MM-dd")), "Leave management starts in the current month");
            all.Checked = true;
            check(list.Items.Count == 2, "All-month toggle reveals hidden leave history");
            all.Checked = false; list.SelectedIndex = 0;
            form.Controls["AbsencePercent"].Text = "50";
            ((Button)form.AcceptButton).PerformClick();
            Settings result = Storage.Load();
            check(result.Absences.Count == 2 && result.Absences[0].PayPercent == 0 && result.Absences[1].PayPercent == 50,
                "Editing a filtered row changes only that record and preserves earlier leave");
        }
        ui.OvertimeEntries.Add(new OvertimeEntry { Start = priorMonth.AddHours(18), Minutes = 120, HourlyRate = 50 });
        ui.OvertimeEntries.Add(new OvertimeEntry { Start = workday.AddHours(18), Minutes = 60, HourlyRate = 50 });
        ui.LeaveEntries.Add(new LeaveEntry { Date = priorMonth.AddDays(1), Minutes = 30 });
        using (OvertimeForm form = new OvertimeForm(ui))
        {
            form.Opacity = 0; form.Show(); Application.DoEvents();
            ListBox overtime = (ListBox)form.Controls["OvertimeEntries"];
            ListBox leave = (ListBox)form.Controls["LeaveEntries"];
            CheckBox all = (CheckBox)form.Controls["AllRecordMonths"];
            check(overtime.Items.Count == 1 && leave.Items.Count == 0, "Overtime and manual time-off default to this month");
            all.Checked = true;
            check(overtime.Items.Count == 2 && leave.Items.Count == 1, "All-month toggle restores overtime and time-off history");
            all.Checked = false; overtime.SelectedIndex = 0;
            ((Button)form.Controls["RemoveOvertime"]).PerformClick();
            ((Button)form.AcceptButton).PerformClick();
            Settings result = Storage.Load();
            check(result.OvertimeEntries.Count == 1 && result.OvertimeEntries[0].Start == ui.OvertimeEntries[0].Start && result.LeaveEntries.Count == 1,
                "Removing the visible overtime row keeps hidden overtime and manual usage");
        }
        ui.Absences.RemoveAt(1);
        ui.OvertimeEntries.Clear();
        ui.LeaveEntries.Clear();
        using (SettingsForm form = new SettingsForm(ui))
        {
            form.Opacity = 0; form.Show(); Application.DoEvents();
            ((ComboBox)form.Controls["WorkMode"]).SelectedIndex = 1;
            ((Button)form.AcceptButton).PerformClick();
            check(form.Result != null && form.Result.WorkMode == 1 && form.Result.Absences.Count == 1
                && WorkClock.IsWorkingDay(form.Result, pastSaturday), "Changing to double rest in the real settings form no longer rejects prior-month Saturday leave");
        }
    }
}
