using System;

namespace ApexInsurance.Services.Dto
{
    public class SavedViewDto
    {
        public int Id { get; set; }
        public string ViewType { get; set; }
        public string Name { get; set; }
        public string CriteriaJson { get; set; }
        public bool IsShared { get; set; }
        public bool IsDefault { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? LastUsedDate { get; set; }
    }

    public class SavedViewCreateRequest
    {
        public string ViewType { get; set; }
        public string Name { get; set; }
        public string CriteriaJson { get; set; }
    }

    public class SavedViewUpdateRequest
    {
        public string Name { get; set; }
        public string CriteriaJson { get; set; }
    }
}
