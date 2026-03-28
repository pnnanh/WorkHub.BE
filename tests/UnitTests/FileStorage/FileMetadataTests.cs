using FileStorage.Domain.Aggregates;
using FluentAssertions;
using SharedKernel.Domain.Enums;

namespace UnitTests.FileStorage;

public class FileMetadataTests
{
    [Fact(DisplayName = "FILE-P0-01 Upload metadata should reject file larger than 50MB")]
    public void Create_ShouldFail_WhenSizeExceeds50Mb()
    {
        var result = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 52_428_801,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FileMetadata.FileTooLarge");
    }

    [Fact(DisplayName = "FILE-P0-01 Upload metadata should allow file size exactly 50MB")]
    public void Create_ShouldSucceed_WhenSizeIsExactly50Mb()
    {
        var result = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 52_428_800,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.Size.Should().Be(52_428_800);
    }

    [Fact(DisplayName = "FILE-P0-01 Upload metadata should reject non-positive file size")]
    public void Create_ShouldFail_WhenSizeIsNotPositive()
    {
        var result = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 0,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FileMetadata.InvalidSize");
    }

    [Fact(DisplayName = "FILE-P0-03 Upload metadata should require uploader id")]
    public void Create_ShouldFail_WhenUploaderIdIsEmpty()
    {
        var result = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 1024,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.Empty,
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FileMetadata.InvalidUploadedBy");
    }

    [Fact(DisplayName = "FILE-P0-03 Upload metadata should require content type")]
    public void Create_ShouldFail_WhenContentTypeIsMissing()
    {
        var result = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: string.Empty,
            size: 1024,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.NewGuid(),
            utcNow: DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FileMetadata.ContentTypeRequired");
    }

    [Fact(DisplayName = "FILE-P0-04 Public file should be accessible to any user")]
    public void CanAccessBy_ShouldReturnTrue_WhenAccessControlIsPublic()
    {
        var metadata = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 1024,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.NewGuid(),
            utcNow: DateTime.UtcNow,
            accessControl: FileAccessControl.Public).Value;

        var canAccess = metadata.CanAccessBy(Guid.NewGuid());

        canAccess.Should().BeTrue();
    }

    [Fact(DisplayName = "FILE-P0-04 Private file should only be accessible by uploader")]
    public void CanAccessBy_ShouldReturnFalse_WhenPrivateAndRequesterIsNotUploader()
    {
        var uploaderId = Guid.NewGuid();
        var metadata = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 1024,
            storagePath: "/uploads/report.pdf",
            uploadedBy: uploaderId,
            utcNow: DateTime.UtcNow,
            accessControl: FileAccessControl.Private).Value;

        var canAccess = metadata.CanAccessBy(Guid.NewGuid());

        canAccess.Should().BeFalse();
    }

    [Fact(DisplayName = "FILE-P0-06 Update file name should validate max length")]
    public void UpdateFileName_ShouldFail_WhenNameTooLong()
    {
        var metadata = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 1024,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.NewGuid(),
            utcNow: DateTime.UtcNow).Value;

        var tooLongName = new string('a', 256);
        var result = metadata.UpdateFileName(tooLongName);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FileMetadata.FileNameTooLong");
    }

    [Fact(DisplayName = "FILE-P0-06 Update file name should succeed with valid value")]
    public void UpdateFileName_ShouldSucceed_WhenInputIsValid()
    {
        var metadata = FileMetadata.Create(
            fileName: "file-1",
            originalFileName: "report.pdf",
            contentType: "application/pdf",
            size: 1024,
            storagePath: "/uploads/report.pdf",
            uploadedBy: Guid.NewGuid(),
            utcNow: DateTime.UtcNow).Value;

        var result = metadata.UpdateFileName("updated-report.pdf");

        result.IsSuccess.Should().BeTrue();
        metadata.OriginalFileName.Should().Be("updated-report.pdf");
    }
}
