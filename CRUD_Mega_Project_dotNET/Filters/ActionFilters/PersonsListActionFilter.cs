using Microsoft.AspNetCore.Mvc.Filters;

namespace CRUD_Mega_Project_dotNET.Filters.ActionFilters
{
    public class PersonsListActionFilter : IActionFilter
    {
        private readonly ILogger<PersonsListActionFilter> _logger;

        public PersonsListActionFilter(ILogger<PersonsListActionFilter> logger)
        {
            _logger = logger;
        }

        public void OnActionExecuting(ActionExecutingContext context)
        {
            _logger.LogInformation("DEEPZ: PersonsListActionFilter.OnActionExecuting()");
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
            _logger.LogInformation("DEEPZ: PersonsListActionFilter.OnActionExecuted()");
        }

       
    }
}
