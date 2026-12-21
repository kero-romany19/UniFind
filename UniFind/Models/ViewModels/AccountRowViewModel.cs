namespace UniFind.ViewModels
{
    // One row of the Admin "Registered accounts" table.
    public class AccountRowViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsAdmin { get; set; }
        public int ReportCount { get; set; }
    }
}