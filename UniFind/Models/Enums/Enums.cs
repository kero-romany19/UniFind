namespace UniFind.Models.Enums
{
    public enum ReportType { Lost, Found }

    // Review status of a student's report.
    public enum ReportStatus { Pending, Approved, Rejected }

    // Lifecycle status of a PUBLISHED item (different concept from ReportStatus).
    public enum LostItemStatus { Searching, Returned, Closed }
    public enum FoundItemStatus { WaitingForOwner, Returned, Closed }
}