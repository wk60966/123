using System.IO;
using System.IO.Compression;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;

namespace NovogodniyRabochiyStol.Services;

public sealed record ReportFigure(int Number, string Caption, string Hint)
{
    public string Name => $"figure-2-{Number}.png";
    public string Title => $"Рисунок 2.{Number} – {Caption}";
}

public static class ReportAlbum
{
    public static IReadOnlyList<ReportFigure> Figures { get; } = Array.AsReadOnly(new ReportFigure[]
    {
        new(1,"Каталог новогодних шаблонов","Откройте «Шаблоны». Покажите обе обязательные композиции."),
        new(2,"Расположение элементов шаблона «Зимний уют»","Выберите «Зимний уют». Оставьте часы и блюдо в поле зрения."),
        new(3,"Редактор оформления с пользовательским фоном","Откройте свою фотографию. Проверьте, нет ли личных данных в кадре."),
        new(4,"Настройка подложки и цвета часов","Выберите часы. Откройте настройки фона, цвета и прозрачности."),
        new(5,"Часы, дата и две отдельные надписи в редакторе","Включите часы и дату. Добавьте поздравление и имя отдельными слоями."),
        new(6,"Настройка интенсивности снегопада","Включите снег. Прокрутите настройки до выбора интенсивности."),
        new(7,"Уведомление о недоступности погоды","Без интернета нажмите «Обновить». Для отдельного показа кэша используйте «Только кэш до выхода»."),
        new(8,"Управление предварительным просмотром","Начните предпросмотр. Покажите «В проект» и «Отмена»."),
        new(9,"Способы применения оформления рабочего стола","Откройте «Рабочий стол». Для снимка не нужно менять обои.")
    });

    public static BitmapSource Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is <= 0 or > 16_777_216) throw new InvalidDataException("Снимок пуст или больше 16 МБ.");
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        var frame = decoder.Frames[0];
        if (frame.PixelWidth is <= 0 or > 4096 || frame.PixelHeight is <= 0 or > 4096 ||
            (long)frame.PixelWidth * frame.PixelHeight > 8_500_000)
            throw new InvalidDataException("Слишком большой снимок. Используйте кадр из окна приложения.");
        var copy = new WriteableBitmap(frame);
        copy.Freeze();
        return copy;
    }

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace P = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace WP = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace Pic = "http://schemas.openxmlformats.org/drawingml/2006/picture";

    public static (long Width,long Height) Fit(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        double scale = Math.Min(15.45 * 360000 / width, 8.20 * 360000 / height);
        return (Math.Max(1L,(long)(width * scale)),Math.Max(1L,(long)(height * scale)));
    }

    private static XElement Picture(ReportFigure figure, string rel, int id, int width, int height)
    {
        var (cx,cy) = Fit(width,height);
        XElement Extent(XName name) => new(name, new XAttribute("cx",cx),new XAttribute("cy",cy));
        var picture = new XElement(Pic+"pic",
            new XElement(Pic+"nvPicPr",
                new XElement(Pic+"cNvPr",new XAttribute("id",id),new XAttribute("name",figure.Name)),
                new XElement(Pic+"cNvPicPr")),
            new XElement(Pic+"blipFill",new XElement(A+"blip",new XAttribute(R+"embed",rel)),
                new XElement(A+"stretch",new XElement(A+"fillRect"))),
            new XElement(Pic+"spPr",new XElement(A+"xfrm",
                new XElement(A+"off",new XAttribute("x",0),new XAttribute("y",0)),Extent(A+"ext")),
                new XElement(A+"prstGeom",new XAttribute("prst","rect"),new XElement(A+"avLst"))));
        return new XElement(W+"drawing",new XElement(WP+"inline",Extent(WP+"extent"),
            new XElement(WP+"docPr",new XAttribute("id",id),new XAttribute("name",figure.Name),new XAttribute("descr",figure.Caption)),
            new XElement(WP+"cNvGraphicFramePr",new XElement(A+"graphicFrameLocks",new XAttribute("noChangeAspect",1))),
            new XElement(A+"graphic",new XElement(A+"graphicData",new XAttribute("uri",Pic.NamespaceName),picture))));
    }

    private static XDocument Document(ZipArchive input,string name)
    {
        using var raw = (input.GetEntry(name) ?? throw new InvalidDataException("В DOCX нет " + name)).Open();
        using var reader = XmlReader.Create(raw,new XmlReaderSettings
            { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8_000_000 });
        return XDocument.Load(reader,LoadOptions.PreserveWhitespace);
    }

    public static void Build(string template, string folder, string destination)
    {
        if (!Path.GetExtension(template).Equals(".docx",StringComparison.OrdinalIgnoreCase) ||
            !Path.GetExtension(destination).Equals(".docx",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Выберите документ в формате DOCX.");
        if (File.Exists(destination)) throw new IOException("Для копии укажите новое имя. Замена файлов отключена.");
        using var source = File.OpenRead(template);
        if (source.Length > 16_777_216) throw new InvalidDataException("Выберите отчёт до 16 МБ.");
        using var input = new ZipArchive(source,ZipArchiveMode.Read);
        var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long limit = 32 * 1024 * 1024;
        if (input.Entries.Count > 250) throw new InvalidDataException("Слишком много частей DOCX.");
        foreach (var e in input.Entries)
        {
            if (e.Length > limit || !unique.Add(e.FullName) || e.FullName.Contains('\\') ||
                e.FullName.StartsWith('/') || e.FullName.Split('/').Contains("..") ||
                e.FullName.EndsWith(".bin",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Выберите исходный отчёт без макросов и вложенных объектов.");
            limit -= e.Length;
        }

        const string main = "word/document.xml", links = "word/_rels/document.xml.rels";
        var body = Document(input,main);
        var relations = Document(input,links);
        var types = Document(input,"[Content_Types].xml");
        if (relations.Root?.Name != P+"Relationships" ||
            !types.Descendants().Any(n => (string?)n.Attribute("ContentType") == "image/png" &&
                (string?)n.Attribute("Extension") == "png"))
            throw new InvalidDataException("Отчёт не соответствует исходному шаблону.");
        var cells = new List<XElement>();
        foreach (var figure in Figures)
        {
            var tables = body.Descendants(W+"tbl").Where(t =>
                (string?)t.Element(W+"tblPr")?.Element(W+"tblCaption")?.Attribute(W+"val") == figure.Title).ToArray();
            if (tables.Length == 0)
            {
                var prefix = $"Рисунок 2.{figure.Number} – ";
                var captions=body.Descendants(W+"p").Where(p=>string.Concat(p.Descendants(W+"t").Select(t=>t.Value)).Trim().StartsWith(prefix,StringComparison.Ordinal)).ToArray();
                var prior=captions.Length==1?captions[0].ElementsBeforeSelf().LastOrDefault():null;
                var cellsInPrior=prior?.Descendants(W+"tc").ToArray();
                var picture=prior?.Name==W+"p"?prior:cellsInPrior?.Length==1?cellsInPrior[0].Elements(W+"p").SingleOrDefault():null;
                if(picture==null||picture.Descendants(WP+"inline").Count()!=1||picture.Descendants(W+"t").Any()||
                   picture.Descendants(W+"drawing").Count()!=1||picture.Descendants(W+"bookmarkStart").Any())
                    throw new InvalidDataException($"Не найден отдельный макет перед подписью 2.{figure.Number}.");
                cells.Add(picture);
                if(!File.Exists(Path.Combine(folder,figure.Name)))throw new FileNotFoundException("Отсутствует "+figure.Name);
                continue;
            }
            if (tables.Length != 1 || tables[0].Descendants(W+"tc").Count() != 1 ||
                tables[0].Descendants(W+"drawing").Any() || tables[0].Descendants(W+"p").Count() != 1 ||
                string.Concat(tables[0].ElementsAfterSelf().FirstOrDefault()?.Descendants(W+"t").Select(n => n.Value)
                    ?? Enumerable.Empty<string>()).Trim() != figure.Title)
                throw new InvalidDataException($"Нужна исходная пустая рамка и подпись к рисунку 2.{figure.Number}.");
            cells.Add(tables[0].Descendants(W+"p").Single());
            if (!File.Exists(Path.Combine(folder,figure.Name)))
                throw new FileNotFoundException("Отсутствует " + figure.Name);
        }
        var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                foreach (var e in input.Entries)
                {
                    if (e.FullName == main || e.FullName == links) continue;
                    using var original = e.Open();
                    using var target = output.CreateEntry(e.FullName).Open();
                    original.CopyTo(target);
                }
                int id = body.Descendants(WP+"docPr").Select(n => (int?)n.Attribute("id") ?? 0).DefaultIfEmpty().Max();
                foreach (var figure in Figures)
                {
                    var image = Read(Path.Combine(folder,figure.Name));
                    string rel = "rIdPhoto" + Guid.NewGuid().ToString("N");
                    var media = "media/" + rel + ".png";
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(image));
                    using var encoded = new MemoryStream();
                    encoder.Save(encoded);
                    encoded.Position = 0;
                    using (var png = output.CreateEntry("word/" + media,CompressionLevel.NoCompression).Open())
                        encoded.CopyTo(png);
                    relations.Root!.Add(new XElement(P+"Relationship",new XAttribute("Id",rel),
                        new XAttribute("Type",R.NamespaceName+"/image"),new XAttribute("Target",media)));
                    var paragraph = cells[figure.Number-1];
                    paragraph.Elements().Where(e => e.Name != W+"pPr").Remove();
                    paragraph.Add(new XElement(W+"r",new XElement(W+"rPr",new XElement(W+"sz",new XAttribute(W+"val","2"))),
                        Picture(figure,rel,checked(++id),image.PixelWidth,image.PixelHeight)));
                }
                using (var xml = output.CreateEntry(main).Open()) body.Save(xml,SaveOptions.DisableFormatting);
                using (var xml = output.CreateEntry(links).Open()) relations.Save(xml,SaveOptions.DisableFormatting);
            }
            File.Move(temp,destination,false);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
