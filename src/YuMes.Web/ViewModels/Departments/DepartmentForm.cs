using System.ComponentModel.DataAnnotations;
using YuMes.Domain.Entities;

namespace YuMes.Web.ViewModels.Departments;

public sealed class DepartmentForm
{
    [Required, StringLength(Department.NameLimit)]
    public string Name { get; set; } = "";

    [StringLength(Department.DescriptionLimit)]
    public string? Description { get; set; }
}
