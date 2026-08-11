using System.Collections.Generic;
using ApexInsurance.Services.Dto;

namespace ApexInsurance.Services.SavedViews
{
    public enum SavedViewSaveOutcome
    {
        Success,
        DuplicateName,
        InvalidCriteria,
        InvalidRequest,
        NotFound
    }

    public class SavedViewSaveResult
    {
        public SavedViewSaveOutcome Outcome { get; set; }
        public SavedViewDto View { get; set; }
        public string Error { get; set; }
    }

    public interface ISavedViewService
    {
        IList<SavedViewDto> List(int userId, string viewType);
        SavedViewSaveResult Create(int userId, SavedViewCreateRequest request);
        SavedViewSaveResult Update(int userId, int id, SavedViewUpdateRequest request);
        bool Delete(int userId, int id);
        string Apply(int userId, int id);
    }
}
