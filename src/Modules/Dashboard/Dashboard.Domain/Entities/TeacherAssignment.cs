using School.SharedKernel.Primitives;

namespace School.Dashboard.Domain.Entities;

public class TeacherAssignment : TenantEntity
{
    protected TeacherAssignment() { }

    public Guid ClassRoomId { get; private set; }
    public Guid SectionId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public Guid TeacherUserId { get; private set; }
    public bool IsClassTeacher { get; private set; }

    public static TeacherAssignment Create(
        Guid tenantId,
        Guid classRoomId,
        Guid sectionId,
        Guid teacherUserId,
        Guid? subjectId = null,
        bool isClassTeacher = false)
    {
        return new TeacherAssignment
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            ClassRoomId = classRoomId,
            SectionId = sectionId,
            SubjectId = subjectId,
            TeacherUserId = teacherUserId,
            IsClassTeacher = isClassTeacher,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void SetClassTeacher(bool isClassTeacher)
    {
        IsClassTeacher = isClassTeacher;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
