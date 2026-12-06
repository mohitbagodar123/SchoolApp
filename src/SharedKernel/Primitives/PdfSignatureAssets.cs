namespace School.SharedKernel.Primitives;

public sealed record PdfSignatureAssets(
    byte[]? ClassTeacherSignature = null,
    string? ClassTeacherName = null,
    byte[]? PrincipalSignature = null,
    string? PrincipalName = null,
    byte[]? SchoolSeal = null,
    byte[]? ExamControllerSignature = null,
    string? ExamControllerName = null,
    byte[]? AuthorizedSignatory = null,
    string? AuthorizedSignatoryName = null);
