using System.ComponentModel.DataAnnotations;

namespace EventEaseManagement.Models
{
    public class EventType
    {
        public int EventTypeId { get; set; }

        [Required(ErrorMessage = "Event type name is required.")]
        [StringLength(50, ErrorMessage = "Event type name cannot be longer than 50 characters.")]
        public string TypeName { get; set; }
    }
}