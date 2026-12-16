using StudentSystem.Domain.Common;
using StudentSystem.Domain.Common.Exceptions;

namespace StudentSystem.Domain.Programs;

public sealed class TrainingProgram : AggregateRoot
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Faculty { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private TrainingProgram() { }

    public static TrainingProgram Create(string code, string name, string faculty, DateTimeOffset createdAtUtc, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new BusinessRuleException("Mã chương trình đào tạo không được để trống.", "invalid_program_code");
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Tên chương trình đào tạo không được để trống.", "invalid_program_name");

        return new TrainingProgram
        {
            Id = id ?? Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Faculty = faculty?.Trim() ?? string.Empty,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Update(string name, string faculty)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Tên chương trình đào tạo không được để trống.", "invalid_program_name");

        Name = name.Trim();
        Faculty = faculty?.Trim() ?? string.Empty;
    }
}
