using System;
using ApexInsurance.Data;
using ApexInsurance.Data.Repositories;
using ApexInsurance.Domain.Entities;
using Xunit;

namespace ApexInsurance.Services.Tests
{
    public class SavedViewStructureSmokeTests
    {
        [Fact]
        public void IUnitOfWork_ExposesSavedViewsRepository()
        {
            var property = typeof(IUnitOfWork).GetProperty("SavedViews");
            Assert.NotNull(property);
            Assert.Equal(typeof(IRepository<SavedView>), property.PropertyType);
        }

        [Fact]
        public void SavedView_HasExpectedShape()
        {
            var view = new SavedView
            {
                UserId = 42,
                ViewType = "AdvancedSearch",
                Name = "My search",
                CriteriaJson = "[{\"field\":\"assured\",\"operator\":\"contains\",\"value\":\"acme\"}]"
            };

            Assert.Equal(42, view.UserId);
            Assert.Equal("AdvancedSearch", view.ViewType);
            Assert.Equal("My search", view.Name);
            Assert.False(view.IsShared);
            Assert.False(view.IsDefault);
            Assert.Null(view.LastUsedDate);
            Assert.True((DateTime.UtcNow - view.CreatedDate).TotalMinutes < 1);
        }
    }
}
