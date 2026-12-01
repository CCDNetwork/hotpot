using System.Linq;
using ClosedXML.Excel;
using Ccd.Server.Deduplication;
using Xunit;

namespace Ccd.Tests.Deduplication;

/// <summary>
/// The file returned by the Booking check (wizard step 3) must not carry the two
/// File check columns ("Duplicate of (excel row number)", "Row errors"): they are
/// always empty there, because only a valid file reaches the Booking check.
/// </summary>
public class BookingCheckFileColumnsTests
{
    private static readonly string[] UploadHeaders =
        ["Head of Household ID", "Spouse ID", "Modality", "Amount", "Currency", "Start Date", "End Date", "Rounds"];

    private static IXLWorksheet FileAfterFileCheck()
    {
        var sheet = new XLWorkbook().AddWorksheet("Upload_Template");
        var headers = UploadHeaders
            .Append(BookingService.DuplicateOfRowHeader)
            .Append(BookingService.RowErrorsHeader)
            .ToArray();
        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        object[] row = ["630000001", "", "MPCA", "1250", "ILS", "20290701", "20290731", "1"];
        for (var i = 0; i < row.Length; i++)
            sheet.Cell(2, i + 1).Value = row[i].ToString();
        return sheet;
    }

    private static string[] Headers(IXLWorksheet sheet) =>
        Enumerable.Range(1, sheet.LastColumnUsed().ColumnNumber())
            .Select(c => sheet.Cell(1, c).GetString())
            .ToArray();

    [Fact]
    public void FileCheckColumns_AreRemoved_UploadedColumnsAndDataKept()
    {
        var sheet = FileAfterFileCheck();

        BookingService.RemoveFileCheckColumns(sheet);

        Assert.Equal(UploadHeaders, Headers(sheet));
        Assert.Equal("630000001", sheet.Cell(2, 1).GetString());
        Assert.Equal("1", sheet.Cell(2, 8).GetString());
    }

    [Fact]
    public void BookingCheckColumns_FollowStraightAfterTheUploadedColumns()
    {
        var sheet = FileAfterFileCheck();

        BookingService.RemoveFileCheckColumns(sheet);
        // What the Booking check then does: append its columns after the last used one.
        var next = sheet.LastColumnUsed().ColumnNumber() + 1;
        sheet.Cell(1, next).Value = "ID booked";

        Assert.Equal(UploadHeaders.Length + 1, next);
        Assert.Equal("Rounds", sheet.Cell(1, next - 1).GetString());
    }

    [Fact]
    public void FileWithoutFileCheckColumns_IsLeftUnchanged()
    {
        var sheet = new XLWorkbook().AddWorksheet("Upload_Template");
        for (var i = 0; i < UploadHeaders.Length; i++)
            sheet.Cell(1, i + 1).Value = UploadHeaders[i];

        BookingService.RemoveFileCheckColumns(sheet);

        Assert.Equal(UploadHeaders, Headers(sheet));
    }
}
