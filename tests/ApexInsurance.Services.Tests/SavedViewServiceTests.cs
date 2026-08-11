using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using ApexInsurance.Data;
using ApexInsurance.Data.Repositories;
using ApexInsurance.Domain.Entities;
using ApexInsurance.Services.Dto;
using ApexInsurance.Services.SavedViews;
using Xunit;

namespace ApexInsurance.Services.Tests
{
    public class SavedViewServiceTests
    {
        private static (SavedViewService Service, FakeUnitOfWork UnitOfWork) CreateService()
        {
            var uow = new FakeUnitOfWork();
            return (new SavedViewService(uow), uow);
        }

        [Fact]
        public void Create_ThenList_ReturnsIt()
        {
            var (service, _) = CreateService();

            var result = service.Create(1, new SavedViewCreateRequest
            {
                ViewType = "AdvancedSearch",
                Name = "My search",
                CriteriaJson = "[{\"field\":\"assured\",\"operator\":\"contains\",\"value\":\"acme\"}]"
            });

            Assert.Equal(SavedViewSaveOutcome.Success, result.Outcome);
            Assert.NotNull(result.View);

            var list = service.List(1, "AdvancedSearch");
            Assert.Single(list);
            Assert.Equal("My search", list[0].Name);
        }

        [Fact]
        public void Create_DuplicateNameForSameUserAndViewType_ReturnsConflict()
        {
            var (service, _) = CreateService();
            service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Dup", CriteriaJson = "[]" });

            var result = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Dup", CriteriaJson = "[]" });

            Assert.Equal(SavedViewSaveOutcome.DuplicateName, result.Outcome);
            Assert.Null(result.View);
        }

        [Fact]
        public void Create_DuplicateNameForDifferentUser_Succeeds()
        {
            var (service, _) = CreateService();
            service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Dup", CriteriaJson = "[]" });

            var result = service.Create(2, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Dup", CriteriaJson = "[]" });

            Assert.Equal(SavedViewSaveOutcome.Success, result.Outcome);
        }

        [Fact]
        public void Update_ReSavingUnderTheSameName_DoesNotFalselyReportDuplicate()
        {
            // Regression test: the duplicate check must exclude the row being updated (v.Id != id),
            // otherwise re-saving a view under its own current name — the common "Save" (not
            // "Save and Search") case when nothing changed but the criteria — looks like a
            // collision with itself.
            var (service, _) = CreateService();
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Same Name", CriteriaJson = "[]" }).View;

            var result = service.Update(1, created.Id, new SavedViewUpdateRequest { Name = "Same Name", CriteriaJson = "[{\"field\":\"status\"}]" });

            Assert.Equal(SavedViewSaveOutcome.Success, result.Outcome);
        }

        [Fact]
        public void Update_RenamingToAnotherExistingNameForSameUser_ReturnsConflict()
        {
            var (service, _) = CreateService();
            service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Taken", CriteriaJson = "[]" });
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Original", CriteriaJson = "[]" }).View;

            var result = service.Update(1, created.Id, new SavedViewUpdateRequest { Name = "Taken", CriteriaJson = "[]" });

            Assert.Equal(SavedViewSaveOutcome.DuplicateName, result.Outcome);
        }

        [Fact]
        public void Create_InvalidViewType_ReturnsInvalidRequest()
        {
            var (service, _) = CreateService();

            var result = service.Create(1, new SavedViewCreateRequest { ViewType = "NotARealType", Name = "x", CriteriaJson = "[]" });

            Assert.Equal(SavedViewSaveOutcome.InvalidRequest, result.Outcome);
        }

        [Fact]
        public void Create_NameOverMaxLength_ReturnsInvalidRequest()
        {
            var (service, _) = CreateService();

            var result = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = new string('a', 201), CriteriaJson = "[]" });

            Assert.Equal(SavedViewSaveOutcome.InvalidRequest, result.Outcome);
        }

        [Fact]
        public void Update_ByOwningUser_Succeeds()
        {
            var (service, _) = CreateService();
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Original", CriteriaJson = "[]" }).View;

            var result = service.Update(1, created.Id, new SavedViewUpdateRequest { Name = "Renamed", CriteriaJson = "[{\"field\":\"status\"}]" });

            Assert.Equal(SavedViewSaveOutcome.Success, result.Outcome);
            Assert.Equal("Renamed", result.View.Name);
        }

        [Fact]
        public void Update_ByNonOwningUser_ReturnsNotFound()
        {
            var (service, _) = CreateService();
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Original", CriteriaJson = "[]" }).View;

            var result = service.Update(2, created.Id, new SavedViewUpdateRequest { Name = "Hijacked", CriteriaJson = "[]" });

            Assert.Equal(SavedViewSaveOutcome.NotFound, result.Outcome);
        }

        [Fact]
        public void Delete_ByOwningUser_RemovesIt()
        {
            var (service, _) = CreateService();
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "ToDelete", CriteriaJson = "[]" }).View;

            var deleted = service.Delete(1, created.Id);

            Assert.True(deleted);
            Assert.Empty(service.List(1, "AdvancedSearch"));
        }

        [Fact]
        public void Delete_ByNonOwningUser_ReturnsFalseAndDoesNotRemove()
        {
            var (service, _) = CreateService();
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Protected", CriteriaJson = "[]" }).View;

            var deleted = service.Delete(2, created.Id);

            Assert.False(deleted);
            Assert.Single(service.List(1, "AdvancedSearch"));
        }

        [Fact]
        public void Apply_ByOwningUser_ReturnsCriteriaAndBumpsLastUsedDate()
        {
            var (service, _) = CreateService();
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Apply me", CriteriaJson = "[{\"field\":\"assured\"}]" }).View;

            var criteriaJson = service.Apply(1, created.Id);

            Assert.Equal("[{\"field\":\"assured\"}]", criteriaJson);
            var reloaded = service.List(1, "AdvancedSearch").Single();
            Assert.NotNull(reloaded.LastUsedDate);
        }

        [Fact]
        public void Apply_ByNonOwningUser_ReturnsNull()
        {
            var (service, _) = CreateService();
            var created = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Private", CriteriaJson = "[]" }).View;

            var criteriaJson = service.Apply(2, created.Id);

            Assert.Null(criteriaJson);
        }

        [Fact]
        public void Create_CriteriaJsonOverSizeCap_ReturnsInvalidCriteria()
        {
            var (service, _) = CreateService();
            var oversized = "[" + new string('a', 33 * 1024) + "]";

            var result = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "TooBig", CriteriaJson = oversized });

            Assert.Equal(SavedViewSaveOutcome.InvalidCriteria, result.Outcome);
        }

        [Fact]
        public void Create_MalformedCriteriaJson_ReturnsInvalidCriteria()
        {
            var (service, _) = CreateService();

            var result = service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Malformed", CriteriaJson = "{not json" });

            Assert.Equal(SavedViewSaveOutcome.InvalidCriteria, result.Outcome);
        }

        [Fact]
        public void List_OnlyReturnsMatchingViewTypeForThatUser()
        {
            var (service, _) = CreateService();
            service.Create(1, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Search1", CriteriaJson = "[]" });
            service.Create(1, new SavedViewCreateRequest { ViewType = "PipelineProfile", Name = "Profile1", CriteriaJson = "[]" });
            service.Create(2, new SavedViewCreateRequest { ViewType = "AdvancedSearch", Name = "Search1", CriteriaJson = "[]" });

            var list = service.List(1, "AdvancedSearch");

            Assert.Single(list);
            Assert.Equal("Search1", list[0].Name);
        }

        /// <summary>
        /// Minimal in-memory fake for IUnitOfWork — this codebase has no EF Core InMemory/SQLite
        /// test provider, so SavedViewService is unit-tested against a fake rather than a real DbContext.
        /// Only SavedViews/SaveChanges are implemented; every other member is unused by this service.
        /// </summary>
        private class FakeUnitOfWork : IUnitOfWork
        {
            public FakeRepository<SavedView> SavedViewsFake { get; } = new FakeRepository<SavedView>();

            public IRepository<SavedView> SavedViews => SavedViewsFake;

            public int SaveChanges() => 0;

            public ISubmissionRepository Submissions => throw new NotSupportedException();
            public IPolicyRepository Policies => throw new NotSupportedException();
            public IQuoteRepository Quotes => throw new NotSupportedException();
            public IClaimRepository Claims => throw new NotSupportedException();
            public IDocumentRepository Documents => throw new NotSupportedException();
            public IBrokerRepository Brokers => throw new NotSupportedException();
            public IUserRepository Users => throw new NotSupportedException();
            public IDashboardRepository Dashboard => throw new NotSupportedException();
            public IRepository<Team> Teams => throw new NotSupportedException();
            public IRepository<Insured> Insureds => throw new NotSupportedException();
            public IRepository<Contact> Contacts => throw new NotSupportedException();
            public IRepository<RiskAnswer> RiskAnswers => throw new NotSupportedException();
            public IRepository<Endorsement> Endorsements => throw new NotSupportedException();
            public IRepository<AuthorityRule> AuthorityRules => throw new NotSupportedException();
            public IRepository<AuditLog> AuditLogs => throw new NotSupportedException();
            public IRepository<LoginAudit> LoginAudits => throw new NotSupportedException();
            public IRepository<DocumentAccessLog> DocumentAccessLogs => throw new NotSupportedException();
            public IRepository<WorkflowTask> WorkflowTasks => throw new NotSupportedException();
            public IRepository<TaskComment> TaskComments => throw new NotSupportedException();
            public IRepository<Notification> Notifications => throw new NotSupportedException();
            public IRepository<RateTable> RateTables => throw new NotSupportedException();
            public IRepository<ReferralRule> ReferralRules => throw new NotSupportedException();
            public IRepository<SystemParameter> SystemParameters => throw new NotSupportedException();
            public IRepository<HolidayCalendar> HolidayCalendars => throw new NotSupportedException();
            public IRepository<Coverage> Coverages => throw new NotSupportedException();
            public IRepository<Territory> Territories => throw new NotSupportedException();
            public IRepository<Trade> Trades => throw new NotSupportedException();
            public IRepository<RiskMarketDetail> RiskMarketDetails => throw new NotSupportedException();
            public IRepository<IntegrationActivity> IntegrationActivities => throw new NotSupportedException();
            public IRepository<ScheduledJob> ScheduledJobs => throw new NotSupportedException();

            public void Dispose()
            {
            }
        }

        /// <summary>List-backed fake of IRepository&lt;T&gt; — assigns Ids on Add to mimic IDENTITY columns.</summary>
        private class FakeRepository<T> : IRepository<T> where T : BaseEntity
        {
            private readonly List<T> _items = new List<T>();
            private int _nextId = 1;

            public T GetById(int id) => _items.FirstOrDefault(x => x.Id == id);
            public IEnumerable<T> GetAll() => _items.ToList();
            public IEnumerable<T> Find(Expression<Func<T, bool>> predicate) => _items.AsQueryable().Where(predicate).ToList();
            public T FindOne(Expression<Func<T, bool>> predicate) => _items.AsQueryable().Where(predicate).FirstOrDefault();
            public IQueryable<T> Query() => _items.AsQueryable();
            public bool Any(Expression<Func<T, bool>> predicate) => _items.AsQueryable().Any(predicate);
            public int Count(Expression<Func<T, bool>> predicate = null) => predicate == null ? _items.Count : _items.AsQueryable().Count(predicate);

            public void Add(T entity)
            {
                entity.Id = _nextId++;
                _items.Add(entity);
            }

            public void AddRange(IEnumerable<T> entities)
            {
                foreach (var entity in entities) Add(entity);
            }

            public void Update(T entity)
            {
            }

            public void Remove(T entity)
            {
                _items.RemoveAll(x => x.Id == entity.Id);
            }

            public void RemoveRange(IEnumerable<T> entities)
            {
                foreach (var entity in entities) Remove(entity);
            }
        }
    }
}
