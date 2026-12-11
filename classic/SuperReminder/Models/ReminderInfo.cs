using System;
using System.Collections.Generic;
using Microsoft.Office.Interop.Outlook;

namespace SuperReminder.Models
{
    public class ReminderInfo
    {
        public AppointmentItem Appointment { get; set; }
        
        public ReminderInfo(AppointmentItem appointmentItem = null)
        {
            if(appointmentItem == null)
                return;
            Appointment = appointmentItem;
            StartTime = appointmentItem.StartInStartTimeZone;
            Subject = appointmentItem.Subject;
            Location = appointmentItem.Location;
            Body = appointmentItem.Body;
            Duration = TimeSpan.FromMinutes(appointmentItem.Duration);
        }

        public static readonly int[] PresetSnoozeMinutes = new[] { 0, 1, 3, 5, 10, 15, 30 };

        public DateTime StartTime { get; set; }
        public string Subject { get; set; }
        public string Location { get; set; }
        public string Body { get; set; }
        public TimeSpan Duration { get; set; }

        public IList<int> GetAvailableSnoozeMinutes(DateTime now)
        {
            var minutesLeft = (StartTime - now).TotalMinutes;
            var available = new List<int>();
            foreach (var minutes in PresetSnoozeMinutes)
            {
                if (minutes < minutesLeft)
                    available.Add(minutes);
            }
            return available;
        }

        public void OpenMeeting()
        {
            if (Appointment == null)
                return;

            Appointment.Display(false);
        }

        public void SnoozeBefore(int minutes)
        {
            if (Appointment == null)
                return;
            if (Appointment.ReminderSet)
            {
                Appointment.ReminderMinutesBeforeStart = minutes;
                Appointment.Save();
            }

        }

        public void Dismiss()
        {
            if (Appointment == null)
                return;
            if (Appointment.ReminderSet)
            {
                Appointment.ReminderSet = false;
                Appointment.Save();
            }
        }
    }
}
