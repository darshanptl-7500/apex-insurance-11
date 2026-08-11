using Microsoft.AspNetCore.Mvc;
using ApexInsurance.Api.Filters;
using ApexInsurance.Services.Dto;
using ApexInsurance.Services.SavedViews;

namespace ApexInsurance.Api.Controllers
{
    [Route("api/saved-views")]
    [AuthorizeRole]
    [ApiController]
    public class SavedViewsController : ApexApiControllerBase
    {
        private readonly ISavedViewService _savedViewService;

        public SavedViewsController(ISavedViewService savedViewService)
        {
            _savedViewService = savedViewService;
        }

        [HttpGet]
        [Route("")]
        public IActionResult List(string viewType)
        {
            if (string.IsNullOrWhiteSpace(viewType))
            {
                return BadRequest("viewType is required.");
            }

            return Ok(_savedViewService.List(CurrentUserId, viewType));
        }

        [HttpPost]
        [Route("")]
        public IActionResult Create(SavedViewCreateRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.ViewType) || string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest("viewType and name are required.");
            }

            var result = _savedViewService.Create(CurrentUserId, request);
            return MapSaveResult(result, created: true);
        }

        [HttpPut]
        [Route("{id:int}")]
        public IActionResult Update(int id, SavedViewUpdateRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest("name is required.");
            }

            var result = _savedViewService.Update(CurrentUserId, id, request);
            return MapSaveResult(result, created: false);
        }

        [HttpDelete]
        [Route("{id:int}")]
        public IActionResult Delete(int id)
        {
            var deleted = _savedViewService.Delete(CurrentUserId, id);
            if (!deleted)
            {
                return NotFound();
            }

            return Ok();
        }

        [HttpPost]
        [Route("{id:int}/apply")]
        public IActionResult Apply(int id)
        {
            var criteriaJson = _savedViewService.Apply(CurrentUserId, id);
            if (criteriaJson == null)
            {
                return NotFound();
            }

            return Ok(new { criteriaJson });
        }

        private IActionResult MapSaveResult(SavedViewSaveResult result, bool created)
        {
            switch (result.Outcome)
            {
                case SavedViewSaveOutcome.Success:
                    return created ? Created($"api/saved-views/{result.View.Id}", result.View) : Ok(result.View);
                case SavedViewSaveOutcome.DuplicateName:
                    return Conflict(result.Error);
                case SavedViewSaveOutcome.InvalidCriteria:
                case SavedViewSaveOutcome.InvalidRequest:
                    return BadRequest(result.Error);
                case SavedViewSaveOutcome.NotFound:
                default:
                    return NotFound();
            }
        }
    }
}
