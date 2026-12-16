using System.Text.Json;
using System.Text.Json.Serialization;
namespace Dustline;

public sealed class Profile
{
    public int Coins { get; set; }
    public int Car { get; set; }
    public int Region { get; set; }
    public bool Muted { get; set; }
    public bool[] Owned { get; set; } = [true, false, false];
    public int[] Records { get; set; } = [0, 0, 0];
    public int[][] Parts { get; set; } = [new int[4], new int[4], new int[4]];

    public static Profile Load(string path)
    {
        try
        {
            var p = JsonSerializer.Deserialize(File.ReadAllBytes(path), SaveContext.Default.Profile);
            if (p is { Car: >= 0 and < 3, Region: >= 0 and < 3, Coins: >= 0, Owned.Length: 3, Records.Length: 3, Parts.Length: 3 }
                && p.Owned[0] && p.Parts.All(a => a is { Length: 4 } && a.All(n => n is >= 0 and <= 5))) return p;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    public bool Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(path + ".new", JsonSerializer.SerializeToUtf8Bytes(this, SaveContext.Default.Profile));
            File.Move(path + ".new", path, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}

[JsonSerializable(typeof(Profile))]
internal partial class SaveContext : JsonSerializerContext;
