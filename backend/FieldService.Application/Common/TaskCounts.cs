namespace FieldService.Application.Common;

// Plain numbers for the dashboard. Archived tasks are never counted.
public record TaskCounts(int New, int InProgress, int Overdue, int Unassigned, int CompletedSince);