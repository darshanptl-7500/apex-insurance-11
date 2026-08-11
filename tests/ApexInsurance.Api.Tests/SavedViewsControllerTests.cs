using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ApexInsurance.Api.Controllers;
using ApexInsurance.Api.Infrastructure;
using ApexInsurance.Services.Dto;
using ApexInsurance.Services.SavedViews;
using Xunit;

namespace ApexInsurance.Api.Tests
{
    public class SavedViewsControllerTests
    {
        private static SavedViewsController CreateController(FakeSavedViewService service, int userId)
        {
            var httpContext = new DefaultHttpContext();
            CurrentUserContext.Set(httpContext, new TokenPayload { UserId = userId, Username = "u" + userId, Role = "Underwriter" });

            return new SavedViewsController(service)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext }
            };
        }

        [Fact]
        public void List_UsesCurrentUserId_NotAnyClientSuppliedValue()
        {
            var service = new FakeSavedViewService();
            var controller = CreateController(service, userId: 7);

            controller.List("AdvancedSearch");

            Assert.Equal(7, service.LastUserId);
        }

        [Fact]
        public void Create_UsesCurrentUserId_NotAnyClientSuppliedValue()
        {
            var service = new FakeSavedViewService();
            var controller = CreateController(service, userId: 7);

            controller.Create(new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "x", CriteriaJson = "[]" });

            Assert.Equal(7, service.LastUserId);
        }

        [Fact]
        public void Update_CrossUserRecord_ReturnsNotFound_NotForbidden()
        {
            // Simulates user 99 guessing an id that belongs to a different user: the service
            // (per SavedViewServiceTests) returns NotFound for any id/userId combination that
            // isn't owned by that userId. The controller must map that to 404, not leak existence
            // via a 403, and must never accept a user id from anywhere but CurrentUserId.
            var service = new FakeSavedViewService { UpdateResult = new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.NotFound } };
            var controller = CreateController(service, userId: 99);

            var result = controller.Update(1, new SavedViewUpdateRequest { Name = "hijack", CriteriaJson = "[]" });

            Assert.IsType<NotFoundResult>(result);
            Assert.Equal(99, service.LastUserId);
        }

        [Fact]
        public void Delete_CrossUserRecord_ReturnsNotFound()
        {
            var service = new FakeSavedViewService { DeleteResult = false };
            var controller = CreateController(service, userId: 99);

            var result = controller.Delete(1);

            Assert.IsType<NotFoundResult>(result);
            Assert.Equal(99, service.LastUserId);
        }

        [Fact]
        public void Apply_CrossUserRecord_ReturnsNotFound()
        {
            var service = new FakeSavedViewService { ApplyResult = null };
            var controller = CreateController(service, userId: 99);

            var result = controller.Apply(1);

            Assert.IsType<NotFoundResult>(result);
            Assert.Equal(99, service.LastUserId);
        }

        [Fact]
        public void Create_DuplicateNameOutcome_ReturnsConflict()
        {
            var service = new FakeSavedViewService { CreateResult = new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.DuplicateName, Error = "dup" } };
            var controller = CreateController(service, userId: 1);

            var result = controller.Create(new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "dup", CriteriaJson = "[]" });

            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public void RequestDtos_HaveNoUserIdProperty_SoOwnershipCannotBeSpoofedFromTheBody()
        {
            Assert.Null(typeof(SavedViewCreateRequest).GetProperty("UserId"));
            Assert.Null(typeof(SavedViewUpdateRequest).GetProperty("UserId"));
        }

        private class FakeSavedViewService : ISavedViewService
        {
            public int LastUserId { get; private set; }
            public SavedViewSaveResult CreateResult { get; set; } = new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.Success, View = new SavedViewDto { Id = 1 } };
            public SavedViewSaveResult UpdateResult { get; set; } = new SavedViewSaveResult { Outcome = SavedViewSaveOutcome.Success, View = new SavedViewDto { Id = 1 } };
            public bool DeleteResult { get; set; } = true;
            public string ApplyResult { get; set; } = "[]";

            public IList<SavedViewDto> List(int userId, string viewType)
            {
                LastUserId = userId;
                return new List<SavedViewDto>();
            }

            public SavedViewSaveResult Create(int userId, SavedViewCreateRequest request)
            {
                LastUserId = userId;
                return CreateResult;
            }

            public SavedViewSaveResult Update(int userId, int id, SavedViewUpdateRequest request)
            {
                LastUserId = userId;
                return UpdateResult;
            }

            public bool Delete(int userId, int id)
            {
                LastUserId = userId;
                return DeleteResult;
            }

            public string Apply(int userId, int id)
            {
                LastUserId = userId;
                return ApplyResult;
            }
        }
    }
}
