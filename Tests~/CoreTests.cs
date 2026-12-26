using System;
using System.Globalization;
using System.Linq;
using RavenStudio.AvatarTextures;

public static class CoreTests
{
    private static int count;
    private static void Check(bool ok, string test)
    {
        if (!ok) throw new Exception("FAIL: " + test);
        Console.WriteLine("PASS  " + test);
        count++;
    }

    private static long Rgba(int w, int h) => 4L*w*h;
    private static long BC7(int w, int h) => ((w+3L)/4)*((h+3L)/4)*16;
    public static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        Check(TextureBudget.Estimate(4096,4096,1,0,Rgba)==67108864, "RGBA32 4K, no mipmaps");
        Check(TextureBudget.Estimate(4096,4096,1,2048,Rgba)==16777216, "4K to 2K without mipmaps");
        Check(TextureBudget.Estimate(4096,4096,13,0,Rgba)==89478484, "full RGBA32 mip chain");
        Check(TextureBudget.Estimate(4096,4096,13,2048,Rgba)==22369620, "capped RGBA32 mip chain");
        Check(TextureBudget.Estimate(4096,4096,13,0,BC7)==22369648, "BC7 counts tiny block levels");
        Check(TextureBudget.Estimate(1,8,4,0,Rgba)==60, "one pixel minor axis");
        Check(TextureBudget.Estimate(7,5,3,0,BC7)==96, "non-power-of-two BC7");
        Check(TextureBudget.Estimate(7,5,3,4,BC7)==32, "cap drops whole levels");
        Check(TextureBudget.Estimate(1024,512,2,512,Rgba)==524288, "partial chain");
        Check(TextureBudget.Estimate(512,512,1,2048,Rgba)==1048576, "small image never upscaled");
        Check(TextureBudget.Estimate(1,1,5,0,BC7)==16, "no duplicate 1x1");
        Check(TextureBudget.Estimate(0,16,2,0,BC7)==-1, "invalid dimensions");
        Check(TextureBudget.Estimate(4,4,0,0,BC7)==-1, "invalid levels");
        Check(TextureBudget.Estimate(4,4,2,0,(w,h)=>0)==-1, "unknown size");
        Check(TextureBudget.Estimate(4,4,2,0,(w,h)=>long.MaxValue)==-1, "overflow");
        Check(TextureBudget.Size(1572864)=="1.5 MiB" && TextureBudget.Size(16384)=="16 KiB", "binary units, stable decimal");
        var report = new TextureReport();
        var a = new Usage("Avatar/Hair",0,"GLOSS","_MainTex");
        var b = new Usage("Avatar/Body",1,"Skin","_Detail");
        int reads = 0;
        Func<TextureRecord> make = () => {
            reads++;
            return new TextureRecord { Name = "Shared", Bytes=512, Width=16, Height=8, Levels=1, Format="RGBA",
                Path="Assets/髪,白.png", Readable=true };
        };
        report.Add(1,make,10,20,a);
        report.Add(1,make,10,20,b);
        Check(!report.Rows[1].Shared && report.Rows[1].Uses.Count==2, "two slots in one material");
        report.Add(1,make,10,21,b);
        Check(report.Rows[1].Shared && report.Rows[1].Materials.Count==2, "shared by materials");
        report.Add(1,make,11,21,b);
        Check(report.Rows[1].Renderers.Count==2 && report.Rows[1].Uses.Count==4, "shared by renderers");
        Check(reads==1 && report.Total==512, "identity deduplication");
        report.Add(2,make,11,21,b);
        Check(report.Rows.Count==2 && report.Total==1024,"distinct objects with identical names");
        report.Add(3,()=>new TextureRecord {Name="=1+1"},10,20,a);
        Check(report.Unknown==1 && report.Total==1024, "unknown omitted from total");
        var row = report.Rows[1];
        Check(row.Review && !report.Rows[3].Review, "readability flag");
        Check(row.Matches("gLoSs") && row.Matches("_detail") && row.Matches("body") &&
              row.Matches("髪") && row.Matches("rgba") && !row.Matches("other"), "case-insensitive search");
        row.Savings[512] = 400;
        Check(row.Saving(512)==400 && row.Saving(2048)==0, "per-cap cache");
        Check(TextureBudget.Cell("  @a")=="\"'  @a\"" && TextureBudget.Cell("=2")=="\"'=2\"", "formula guard");
        Check(TextureBudget.Cell("a,\n\"b\"")=="\"a, \"\"b\"\"\"", "CSV quoting");
        var csv = TextureReport.Csv(report.Rows.Values,512);
        Check(csv.Contains("\"'=1+1\"") && csv.Contains("\"Assets/髪,白.png\"") &&
            csv.Contains(",512,400,2,2,4,") && csv.Split('\n').Length==5, "one CSV row per image");
        Check(TextureReport.Csv(Enumerable.Empty<TextureRecord>(),2048).Trim().Split('\n').Length==1, "empty CSV");
        Console.WriteLine("OK  " + count + " assertions");
    }
}
