namespace HMWSSB_Works_Management_API.Models
{
    /// <summary>Filters for GET api/works/proposals.</summary>
    public class ProposalListQuery
    {
        public string? Search { get; set; }
        public string? Head { get; set; }       // budget head: Budget, AMS, Projects ...
        public int? Step { get; set; }          // approval step
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 25;
    }
}
