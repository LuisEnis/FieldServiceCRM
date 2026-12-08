namespace FieldService.Application.DTOs.Admin;

public class SetSubscriptionRequest
{
    // The new last moment the company may use the app. Null removes the end date.
    public DateTime? EndsAtUtc { get; set; }
}