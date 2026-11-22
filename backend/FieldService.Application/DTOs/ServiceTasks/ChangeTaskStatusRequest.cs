using System.ComponentModel.DataAnnotations;
using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.ServiceTasks;

// Archiving and restoring have their own actions, so Archived is rejected here by the service.
public class ChangeTaskStatusRequest
{
    [EnumDataType(typeof(ServiceTaskStatus))]
    public ServiceTaskStatus Status { get; set; }
}