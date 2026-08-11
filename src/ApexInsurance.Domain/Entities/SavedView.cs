using System;

namespace ApexInsurance.Domain.Entities
{
    public class SavedView : BaseEntity
    {
        public int UserId { get; set; }
        public string ViewType { get; set; }
        public string Name { get; set; }
        public string CriteriaJson { get; set; }
        public bool IsShared { get; set; }
        public bool IsDefault { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? LastUsedDate { get; set; }

        public virtual User User { get; set; }

        public SavedView()
        {
            CreatedDate = DateTime.UtcNow;
        }
    }
}
