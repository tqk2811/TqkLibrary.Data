using OfficeOpenXml;
using TqkLibrary.Data.Excel;
using TqkLibrary.Data.Excel.Attributes;
using TqkLibrary.Data.Excel.Enums;

namespace TestProject
{
    public class TestExcelRegression
    {
        [SheetIndex("First")]
        class FirstSheetData : BaseExcelService.BaseData
        {
            [Col("A")]
            public string? Value { get; set; }
        }

        [SheetIndex("Second")]
        class SecondSheetData : BaseExcelService.BaseData
        {
            [Col("A")]
            public string? Value { get; set; }
        }

        [SheetIndex("First")]
        class PreInitializedDictionaryData : BaseExcelService.BaseData
        {
            [ColRange(ColFlag.None, "A", "B")]
            public Dictionary<string, string> Cells { get; set; } = new Dictionary<string, string>();
        }

        [SheetIndex("Named")]
        class NamedSheetData : BaseExcelService.BaseData
        {
            [Col("A")]
            public string? Value { get; set; }
        }

        string _path = string.Empty;

        [SetUp]
        public void Setup()
        {
            _path = Path.Combine(Directory.GetCurrentDirectory(), $"{nameof(TestExcelRegression)}_{Guid.NewGuid():N}.xlsx");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_path)) File.Delete(_path);
        }

        void CreateWorkbook(params (string sheet, string[][] rows)[] sheets)
        {
            using ExcelPackage package = new ExcelPackage();
            foreach (var (sheet, rows) in sheets)
            {
                ExcelWorksheet ws = package.Workbook.Worksheets.Add(sheet);
                for (int r = 0; r < rows.Length; r++)
                    for (int c = 0; c < rows[r].Length; c++)
                        ws.Cells[r + 1, c + 1].Value = rows[r][c];
            }
            package.SaveAs(new FileInfo(_path));
        }

        [Test]
        public async Task GetDatasAsync_ReadsLastRow()
        {
            CreateWorkbook(("First", new[] { new[] { "1" }, new[] { "2" }, new[] { "3" } }));
            var service = new BaseExcelService(_path) { RunInLongRunningTask = false };

            var datas = await service.GetDatasAsync<FirstSheetData>();

            Assert.That(datas.Select(x => x.Value), Is.EqualTo(new[] { "1", "2", "3" }));
        }

        [Test]
        public async Task GetNextDataAsync_ReadsLastRow()
        {
            CreateWorkbook(("First", new[] { new[] { "1" }, new[] { "2" } }));
            var service = new ExcelServiceReadLine(_path) { RunInLongRunningTask = false };

            var first = await service.GetNextDataAsync<FirstSheetData>();
            var second = await service.GetNextDataAsync<FirstSheetData>();
            var third = await service.GetNextDataAsync<FirstSheetData>();

            Assert.That(first?.Value, Is.EqualTo("1"));
            Assert.That(second?.Value, Is.EqualTo("2"));
            Assert.That(third, Is.Null);
        }

        [Test]
        public async Task GetDatasAsync_FillsPreInitializedDictionary()
        {
            CreateWorkbook(("First", new[] { new[] { "a1", "b1" } }));
            var service = new BaseExcelService(_path) { RunInLongRunningTask = false };

            var datas = await service.GetDatasAsync<PreInitializedDictionaryData>();

            Assert.That(datas, Has.Count.EqualTo(1));
            Assert.That(datas[0].Cells["A"], Is.EqualTo("a1"));
            Assert.That(datas[0].Cells["B"], Is.EqualTo("b1"));
        }

        [Test]
        public async Task AppendNewDatasAsync_TracksEmptyRowPerSheet()
        {
            CreateWorkbook(
                ("First", new[] { new[] { "1" }, new[] { "2" }, new[] { "3" } }),
                ("Second", new[] { new[] { "x" } }));
            var service = new BaseExcelService(_path) { RunInLongRunningTask = false };

            await service.AppendNewDataAsync(new FirstSheetData { Value = "4" });
            await service.AppendNewDataAsync(new SecondSheetData { Value = "y" });

            using ExcelPackage package = new ExcelPackage(new FileInfo(_path));
            ExcelWorksheet second = package.Workbook.Worksheets["Second"];
            Assert.That(second.Cells["A1"].Value?.ToString(), Is.EqualTo("x"));
            Assert.That(second.Cells["A2"].Value?.ToString(), Is.EqualTo("y"));
            Assert.That(second.Cells["A3"].Value, Is.Null);
        }

        [Test]
        public async Task AppendNewDatasAsync_NewFile_UsesSheetIndexAttributeName()
        {
            var service = new BaseExcelService(_path) { RunInLongRunningTask = false };

            await service.AppendNewDataAsync(new NamedSheetData { Value = "v" });
            var datas = await service.GetDatasAsync<NamedSheetData>();

            Assert.That(datas.Select(x => x.Value), Is.EqualTo(new[] { "v" }));
        }
    }
}
