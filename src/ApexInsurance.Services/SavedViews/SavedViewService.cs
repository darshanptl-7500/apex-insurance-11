using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ApexInsurance.Data;
using ApexInsurance.Domain.Entities;
using ApexInsurance.Services.Dto;

namespace ApexInsurance.Services.SavedViews
{
    public class SavedViewService : ISavedViewService
    {
        private const int MaxCriteriaJsonLength = 32 * 1024;
        private const int MaxNameLength = 200;
        private static readonly HashSet<string> ValidViewTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "AdvancedSearch", "PipelineProfile", "DayFile"
        };

        private readonly IUnitOfWork _unitOfWork;

        public SavedViewService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        public IList<SavedViewDto> List(int userId, string viewType)
        {
            return _unitOfWork.SavedViews.Query()
                .Where(v => v.UserId == userId && v.ViewType == viewType)
                .OrderByDescending(v => v.CreatedDate)
                .Select(MapToDto)
                .ToList();
        }

        public SavedViewSaveResult Create(int userId, SavedViewCreateRequest request)
        {
            if (!ValidViewTypes.Contains(request.ViewType))
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.InvalidRequest, Error = "viewType must be one of: " + string.Join(", ", ValidViewTypes) + "." };
            }

            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > MaxNameLength)
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.InvalidRequest, Error = $"name must be 1-{MaxNameLength} characters." };
            }

            if (!IsValidCriteriaJson(request.CriteriaJson))
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.InvalidCriteria, Error = "CriteriaJson is missing, malformed, or exceeds the size limit." };
            }

            if (_unitOfWork.SavedViews.Any(v => v.UserId == userId && v.ViewType == request.ViewType && v.Name == request.Name))
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.DuplicateName, Error = $"A saved view named '{request.Name}' already exists." };
            }

            var entity = new SavedView
            {
                UserId = userId,
                ViewType = request.ViewType,
                Name = request.Name,
                CriteriaJson = request.CriteriaJson
            };

            _unitOfWork.SavedViews.Add(entity);

            try
            {
                _unitOfWork.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // The app-level Any() check above is a courtesy for a clean error message; the
                // UQ_SavedViews_User_Type_Name constraint is the real guarantee and can still be
                // hit by a same-user race (e.g. a double-click, or the legacy-import loop firing
                // several creates in parallel). Map that race to the same Conflict outcome.
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.DuplicateName, Error = $"A saved view named '{request.Name}' already exists." };
            }

            return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.Success, View = MapToDto(entity) };
        }

        public SavedViewSaveResult Update(int userId, int id, SavedViewUpdateRequest request)
        {
            var entity = _unitOfWork.SavedViews.Query().FirstOrDefault(v => v.Id == id && v.UserId == userId);
            if (entity == null)
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.NotFound };
            }

            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > MaxNameLength)
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.InvalidRequest, Error = $"name must be 1-{MaxNameLength} characters." };
            }

            if (!IsValidCriteriaJson(request.CriteriaJson))
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.InvalidCriteria, Error = "CriteriaJson is missing, malformed, or exceeds the size limit." };
            }

            if (_unitOfWork.SavedViews.Any(v => v.Id != id && v.UserId == userId && v.ViewType == entity.ViewType && v.Name == request.Name))
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.DuplicateName, Error = $"A saved view named '{request.Name}' already exists." };
            }

            entity.Name = request.Name;
            entity.CriteriaJson = request.CriteriaJson;
            _unitOfWork.SavedViews.Update(entity);

            try
            {
                _unitOfWork.SaveChanges();
            }
            catch (DbUpdateException)
            {
                return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.DuplicateName, Error = $"A saved view named '{request.Name}' already exists." };
            }

            return new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.Success, View = MapToDto(entity) };
        }

        public bool Delete(int userId, int id)
        {
            var entity = _unitOfWork.SavedViews.Query().FirstOrDefault(v => v.Id == id && v.UserId == userId);
            if (entity == null)
            {
                return false;
            }

            _unitOfWork.SavedViews.Remove(entity);
            _unitOfWork.SaveChanges();
            return true;
        }

        public string Apply(int userId, int id)
        {
            var entity = _unitOfWork.SavedViews.Query().FirstOrDefault(v => v.Id == id && v.UserId == userId);
            if (entity == null)
            {
                return null;
            }

            entity.LastUsedDate = DateTime.UtcNow;
            _unitOfWork.SavedViews.Update(entity);
            _unitOfWork.SaveChanges();
            return entity.CriteriaJson;
        }

        private static bool IsValidCriteriaJson(string criteriaJson)
        {
            if (string.IsNullOrEmpty(criteriaJson) || criteriaJson.Length > MaxCriteriaJsonLength)
            {
                return false;
            }

            try
            {
                using (JsonDocument.Parse(criteriaJson))
                {
                    return true;
                }
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static SavedViewDto MapToDto(SavedView entity)
        {
            return new SavedViewDto
            {
                Id = entity.Id,
                ViewType = entity.ViewType,
                Name = entity.Name,
                CriteriaJson = entity.CriteriaJson,
                IsShared = entity.IsShared,
                IsDefault = entity.IsDefault,
                CreatedDate = entity.CreatedDate,
                LastUsedDate = entity.LastUsedDate
            };
        }
    }
}
