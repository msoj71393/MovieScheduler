using System;
namespace MovieScheduler.Models
{
    public class ScheduleEntry
    {
        public string MovieName { get; set; } = string.Empty;
        public string Theater { get; set; } = string.Empty; // e.g., "Downtown Cinema"
        public string Hall { get; set; } = string.Empty; // e.g., "Hall 1"
        public DateTime Date { get; set; } // date only (local)
        = DateTime.Today;
        public TimeSpan StartTime { get; set; } // HH:mm within Date
        public TimeSpan Duration { get; set; } // length of the movie


        public DateTime StartDateTime => Date.Date + StartTime;
        public DateTime EndDateTime => StartDateTime + Duration;
    }
}