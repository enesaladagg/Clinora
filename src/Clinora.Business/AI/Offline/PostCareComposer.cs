using Clinora.Business.AI.Contracts;
using Clinora.Entities.Common;

namespace Clinora.Business.AI.Offline;

/// <summary>Builds post-care instructions from department and drug class templates.</summary>
internal static class PostCareComposer
{
    public static PostCareResult Compose(PostCareRequest request)
    {
        var templates = RuleFiles.PostCare;
        var instructions = new List<string>();
        var warnings = new List<string>();

        var department = TurkishText.NormalizeForSearch(request.DepartmentName);
        foreach (var advice in templates.Departments.Where(d =>
                     department.Contains(d.Keyword, StringComparison.Ordinal)))
        {
            instructions.AddRange(advice.Instructions);
            warnings.AddRange(advice.WarningSigns);
        }

        var classes = request.Medications.Select(m => m.DrugClass).ToHashSet();
        foreach (var advice in templates.DrugClasses.Where(d => classes.Contains(d.DrugClass)))
        {
            instructions.AddRange(advice.Instructions);
            warnings.AddRange(advice.WarningSigns);
        }

        instructions.AddRange(templates.General.Instructions);
        warnings.AddRange(templates.General.WarningSigns);

        if (request.Patient.Allergies.Count > 0)
        {
            instructions.Add(
                $"Kayıtlı alerjilerinizi ({string.Join(", ", request.Patient.Allergies.Select(a => a.Name))}) her başvuruda belirtin.");
        }

        var diagnosis = string.IsNullOrWhiteSpace(request.Diagnosis) ? "Muayene" : request.Diagnosis;
        return new PostCareResult(
            $"{diagnosis} sonrası evde bakım önerileri.",
            instructions.Distinct().ToList(),
            warnings.Distinct().ToList(),
            templates.FollowUp);
    }
}
