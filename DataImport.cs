using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace LeastSquaresWinForms
{
    public static class DataImport
    {
        public static List<PointData> ReadFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Не указан путь к файлу.", "path");
            if (!File.Exists(path))
                throw new FileNotFoundException("Файл не найден.", path);

            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension == ".xlsx")
                return ReadXlsx(path);
            if (extension == ".csv" || extension == ".txt" || extension == ".tsv")
                return ReadDelimitedText(File.ReadAllText(path, Encoding.UTF8));

            throw new NotSupportedException("Поддерживаются файлы Excel .xlsx и текстовые таблицы .csv/.tsv. Старый формат .xls сохраните в .xlsx или CSV.");
        }

        public static List<PointData> ReadDelimitedText(string content)
        {
            if (content == null)
                throw new ArgumentNullException("content");

            List<PointData> points = new List<PointData>();
            string[] lines = content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            char delimiter = DetectDelimiter(lines);
            bool firstNonEmptySeen = false;

            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                string line = lines[lineIndex];
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                List<string> cells = SplitDelimitedLine(line, delimiter);
                if (cells.Count < 2)
                {
                    if (!firstNonEmptySeen)
                    {
                        firstNonEmptySeen = true;
                        continue;
                    }
                    throw new FormatException("В строке " + (lineIndex + 1) + " должно быть не менее двух столбцов: X и Y.");
                }

                double x;
                double y;
                bool validX = NumberParser.TryParse(cells[0], out x);
                bool validY = NumberParser.TryParse(cells[1], out y);

                if (!firstNonEmptySeen)
                {
                    firstNonEmptySeen = true;
                    if (!validX || !validY)
                        continue; // One optional header row (for example: X,Y).
                }

                if (!validX || !validY)
                    throw new FormatException("Не удалось прочитать числа X и Y в строке " + (lineIndex + 1) + ". Проверьте разделитель и десятичный знак.");

                points.Add(new PointData(x, y));
            }

            ValidateImportedPoints(points);
            return points;
        }

        public static List<PointData> ReadGoogleSheet(string inputUrl)
        {
            if (string.IsNullOrWhiteSpace(inputUrl))
                throw new ArgumentException("Укажите ссылку на Google Sheets.", "inputUrl");

            string csvUrl = ConvertGoogleUrlToCsv(inputUrl.Trim());
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (TimeoutWebClient client = new TimeoutWebClient())
            {
                client.Encoding = Encoding.UTF8;
                client.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0 (compatible; LeastSquaresWinForms/1.0)";
                string content;
                try
                {
                    content = client.DownloadString(csvUrl);
                }
                catch (WebException ex)
                {
                    throw new InvalidOperationException("Не удалось загрузить таблицу. Проверьте ссылку и доступ по ссылке. Для закрытой таблицы включите доступ «Все, у кого есть ссылка — читатель». Подробности: " + ex.Message, ex);
                }

                if (content.IndexOf("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    content.IndexOf("<html", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new InvalidOperationException("Google Sheets вернул HTML вместо CSV. Проверьте, что таблица доступна по ссылке и опубликована для просмотра.");

                return ReadDelimitedText(content);
            }
        }

        private static string ConvertGoogleUrlToCsv(string input)
        {
            Uri uri;
            if (!Uri.TryCreate(input, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("Ссылка должна начинаться с http:// или https://.");

            if (!uri.Host.EndsWith("google.com", StringComparison.OrdinalIgnoreCase) &&
                !uri.Host.EndsWith("googleusercontent.com", StringComparison.OrdinalIgnoreCase))
                return input; // Allow a direct .csv URL.

            Match match = Regex.Match(uri.AbsolutePath, @"/spreadsheets/d/([^/]+)", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                if (uri.AbsolutePath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ||
                    uri.Query.IndexOf("output=csv", StringComparison.OrdinalIgnoreCase) >= 0)
                    return input;
                throw new ArgumentException("Не удалось определить ID таблицы в ссылке Google Sheets.");
            }

            string id = match.Groups[1].Value;
            string gid = "0";
            Match gidMatch = Regex.Match(uri.Query + "&" + uri.Fragment.TrimStart('#'), @"(?:\?|&|^)gid=([0-9]+)", RegexOptions.IgnoreCase);
            if (gidMatch.Success)
                gid = gidMatch.Groups[1].Value;

            return "https://docs.google.com/spreadsheets/d/" + Uri.EscapeDataString(id) + "/export?format=csv&gid=" + gid;
        }

        private static List<PointData> ReadXlsx(string path)
        {
            List<PointData> points = new List<PointData>();
            using (ZipArchive archive = ZipFile.OpenRead(path))
            {
                XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                XNamespace relNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
                XNamespace packageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

                ZipArchiveEntry workbookEntry = FindEntry(archive, "xl/workbook.xml");
                if (workbookEntry == null)
                    throw new InvalidDataException("Файл не похож на книгу Excel .xlsx: отсутствует xl/workbook.xml.");

                XDocument workbook;
                using (Stream stream = workbookEntry.Open()) workbook = XDocument.Load(stream);
                XElement firstSheet = workbook.Root.Element(main + "sheets").Elements(main + "sheet").FirstOrDefault();
                if (firstSheet == null)
                    throw new InvalidDataException("В книге Excel нет листов.");

                string relationId = (string)firstSheet.Attribute(relNs + "id");
                string sheetPath = "xl/worksheets/sheet1.xml";
                ZipArchiveEntry relationsEntry = FindEntry(archive, "xl/_rels/workbook.xml.rels");
                if (relationsEntry != null && !string.IsNullOrEmpty(relationId))
                {
                    XDocument relationships;
                    using (Stream stream = relationsEntry.Open()) relationships = XDocument.Load(stream);
                    XElement relationship = relationships.Root.Elements(packageRelNs + "Relationship")
                        .FirstOrDefault(x => string.Equals((string)x.Attribute("Id"), relationId, StringComparison.Ordinal));
                    if (relationship != null)
                    {
                        string target = (string)relationship.Attribute("Target");
                        if (!string.IsNullOrEmpty(target))
                        {
                            if (target.StartsWith("/", StringComparison.Ordinal))
                                sheetPath = target.TrimStart('/');
                            else if (target.StartsWith("xl/", StringComparison.Ordinal))
                                sheetPath = target;
                            else
                                sheetPath = "xl/" + target;
                        }
                    }
                }

                List<string> sharedStrings = ReadSharedStrings(archive, main);
                ZipArchiveEntry sheetEntry = FindEntry(archive, sheetPath);
                if (sheetEntry == null)
                    throw new InvalidDataException("Не удалось найти первый лист книги Excel: " + sheetPath);

                XDocument sheet;
                using (Stream stream = sheetEntry.Open()) sheet = XDocument.Load(stream);
                IEnumerable<XElement> rows = sheet.Descendants(main + "row");
                bool firstNonEmptySeen = false;
                int rowNumber = 0;
                foreach (XElement row in rows)
                {
                    rowNumber++;
                    string xText = null;
                    string yText = null;
                    foreach (XElement cell in row.Elements(main + "c"))
                    {
                        string reference = (string)cell.Attribute("r");
                        int column = GetColumnIndex(reference);
                        if (column != 1 && column != 2)
                            continue;
                        string value = GetCellValue(cell, main, sharedStrings);
                        if (column == 1) xText = value;
                        if (column == 2) yText = value;
                    }

                    if (string.IsNullOrWhiteSpace(xText) && string.IsNullOrWhiteSpace(yText))
                        continue;

                    double x;
                    double y;
                    bool validX = NumberParser.TryParse(xText, out x);
                    bool validY = NumberParser.TryParse(yText, out y);
                    if (!firstNonEmptySeen)
                    {
                        firstNonEmptySeen = true;
                        if (!validX || !validY)
                            continue; // Optional header row.
                    }
                    if (!validX || !validY)
                        throw new FormatException("В Excel на строке " + rowNumber + " в столбцах A и B должны находиться числа X и Y.");

                    points.Add(new PointData(x, y));
                }
            }

            ValidateImportedPoints(points);
            return points;
        }

        private static List<string> ReadSharedStrings(ZipArchive archive, XNamespace main)
        {
            List<string> result = new List<string>();
            ZipArchiveEntry entry = FindEntry(archive, "xl/sharedStrings.xml");
            if (entry == null)
                return result;

            XDocument document;
            using (Stream stream = entry.Open()) document = XDocument.Load(stream);
            foreach (XElement item in document.Descendants(main + "si"))
            {
                StringBuilder value = new StringBuilder();
                foreach (XElement text in item.Descendants(main + "t"))
                    value.Append(text.Value);
                result.Add(value.ToString());
            }
            return result;
        }

        private static string GetCellValue(XElement cell, XNamespace main, IList<string> sharedStrings)
        {
            string type = (string)cell.Attribute("t");
            if (type == "inlineStr")
            {
                StringBuilder value = new StringBuilder();
                foreach (XElement text in cell.Descendants(main + "t")) value.Append(text.Value);
                return value.ToString();
            }

            XElement valueElement = cell.Element(main + "v");
            if (valueElement == null)
                return string.Empty;
            string valueText = valueElement.Value;

            if (type == "s")
            {
                int index;
                if (int.TryParse(valueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out index) &&
                    index >= 0 && index < sharedStrings.Count)
                    return sharedStrings[index];
                return string.Empty;
            }
            return valueText;
        }

        private static int GetColumnIndex(string cellReference)
        {
            if (string.IsNullOrEmpty(cellReference)) return -1;
            int value = 0;
            for (int i = 0; i < cellReference.Length && char.IsLetter(cellReference[i]); i++)
            {
                char c = char.ToUpperInvariant(cellReference[i]);
                value = value * 26 + (c - 'A' + 1);
            }
            return value;
        }

        private static ZipArchiveEntry FindEntry(ZipArchive archive, string name)
        {
            return archive.Entries.FirstOrDefault(e => string.Equals(e.FullName.Replace('\\', '/'), name, StringComparison.OrdinalIgnoreCase));
        }

        private static char DetectDelimiter(string[] lines)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string line = lines[i];
                if (line.IndexOf('\t') >= 0) return '\t';
                int semicolons = line.Count(c => c == ';');
                int commas = line.Count(c => c == ',');
                if (semicolons > 0) return ';';
                if (commas > 0) return ',';
                return '\t';
            }
            return ';';
        }

        private static List<string> SplitDelimitedLine(string line, char delimiter)
        {
            List<string> cells = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                        quoted = !quoted;
                }
                else if (c == delimiter && !quoted)
                {
                    cells.Add(cell.ToString().Trim());
                    cell.Length = 0;
                }
                else
                    cell.Append(c);
            }
            cells.Add(cell.ToString().Trim());
            return cells;
        }

        private static void ValidateImportedPoints(IList<PointData> points)
        {
            if (points.Count < 3)
                throw new InvalidDataException("В файле найдено меньше трёх корректных точек. Для расчёта моделей степени 1 и 2 нужны минимум три точки с разными X.");
        }

        private sealed class TimeoutWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                WebRequest request = base.GetWebRequest(address);
                request.Timeout = 15000;
                return request;
            }
        }
    }
}
