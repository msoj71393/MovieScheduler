using System.Collections.Generic;
namespace MovieScheduler.Models
{
    public class Theater
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Halls { get; set; } = new();
        public override string ToString() => Name;
    }
}