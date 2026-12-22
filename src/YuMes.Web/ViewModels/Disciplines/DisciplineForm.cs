using System.ComponentModel.DataAnnotations;
using YuMes.Domain.Entities;

namespace YuMes.Web.ViewModels.Disciplines;

public sealed class DisciplineForm
{
    [Required, StringLength(Discipline.NameLimit)]
    public string Name { get; set; } = "";

    [StringLength(Discipline.DescriptionLimit)]
    public string? Description { get; set; }
}
