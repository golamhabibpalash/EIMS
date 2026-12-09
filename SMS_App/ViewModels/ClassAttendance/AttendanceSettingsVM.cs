namespace SMS_App.ViewModels.ClassAttendance;

/// <summary>Super-admin switch for who may edit/assign class attendance.</summary>
public class AttendanceSettingsVM
{
    /// <summary>When on, Admin / Super Admin may edit and assign any class's attendance; when off, only the class teacher can.</summary>
    public bool AdminCanEditAttendance { get; set; } = true;
}
