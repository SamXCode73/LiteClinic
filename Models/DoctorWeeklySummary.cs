using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LiteClinic.Models
{
    public class DoctorWeeklySummary
    {
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;

        public string? DoctorSpecialty { get; set; }
        public DateTimeOffset AppointmentDate { get; set; }
        public DateTime AppointmentTime { get; set; }
        public int PatientCount { get; set; }

        public int AttendingNow { get; set; }
        public int Attended { get; set; }
        public int MissedAppointments { get; set; }

        public bool IsAttendingNowVisible => AttendingNow > 0;
        public bool IsAttendedVisible => Attended > 0;
        public bool IsMissedAppointmentsVisible => MissedAppointments > 0;

        public string AppointmentDateFormatted => AppointmentDate.ToString("dddd, MMMM dd");

    }
}
