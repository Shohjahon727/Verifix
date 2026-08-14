namespace Verifix.Application.DTOs.Face;

public record EnrollFaceRequest(float[] Embedding);

public record VerifyFaceRequest(
    Guid EmployeeId,
    float[] Embedding);

public record FaceVerificationResultDto(
    bool IsMatch,
    double Similarity,
    double Threshold,
    string EmployeeName);

public record FaceEnrollmentStatusDto(
    Guid EmployeeId,
    string EmployeeName,
    bool IsEnrolled,
    DateTime? EnrolledAt);
