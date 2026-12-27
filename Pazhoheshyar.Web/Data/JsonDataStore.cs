using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Pazhoheshyar.Web.Models;

namespace Pazhoheshyar.Web.Data;

public class JsonDataStore : IJsonDataStore
{
  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    WriteIndented = true,
    Encoder = JavaScriptEncoder.Create(
          UnicodeRanges.BasicLatin,
          UnicodeRanges.Latin1Supplement,
          UnicodeRanges.Arabic,
          UnicodeRanges.GeneralPunctuation),
    Converters = { new JsonStringEnumConverter() }
  };

  private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

  private readonly object _sync = new();
  private readonly string _appDataDir;
  private readonly string _seedPath;
  private readonly string _runtimePath;
  private DatabaseSnapshot _db;

  public JsonDataStore(IWebHostEnvironment env)
  {
    _appDataDir = Path.Combine(env.ContentRootPath, "App_Data");
    _seedPath = Path.Combine(_appDataDir, "seed-data.json");
    _runtimePath = Path.Combine(_appDataDir, "runtime-data.json");

    Directory.CreateDirectory(_appDataDir);
    _db = LoadOrSeed();
  }

  public T Read<T>(Func<DatabaseSnapshot, T> reader)
  {
    lock (_sync)
    {
      return reader(_db);
    }
  }

  public T ExecuteWrite<T>(Func<DatabaseSnapshot, (bool Persist, T Result)> operation)
  {
    lock (_sync)
    {
      var (persist, result) = operation(_db);
      if (persist)
      {
        SaveUnsafe(_db);
      }
      return result;
    }
  }

  public void ResetToSeed()
  {
    lock (_sync)
    {
      _db = LoadFromFile(_seedPath);
      SaveUnsafe(_db);
    }
  }

  public string GetRawJson()
  {
    lock (_sync)
    {
      return JsonSerializer.Serialize(_db, JsonOptions);
    }
  }

  public static int NextId(IEnumerable<int> existingIds)
      => existingIds.Any() ? existingIds.Max() + 1 : 1;

  private DatabaseSnapshot LoadOrSeed()
  {
    if (File.Exists(_runtimePath))
    {
      var raw = File.ReadAllText(_runtimePath, Utf8NoBom);
      if (!string.IsNullOrWhiteSpace(raw))
      {
        return DeserializeSnapshot(raw, _runtimePath);
      }
    }

    var seeded = LoadFromFile(_seedPath);
    SaveUnsafe(seeded);
    return seeded;
  }

  private static DatabaseSnapshot LoadFromFile(string path)
  {
    if (!File.Exists(path))
    {
      throw new FileNotFoundException($"فایل داده JSON در مسیر '{path}' یافت نشد.", path);
    }

    var raw = File.ReadAllText(path, Utf8NoBom);
    return DeserializeSnapshot(raw, path);
  }

  private static DatabaseSnapshot DeserializeSnapshot(string raw, string sourcePath)
  {
    var snapshot = JsonSerializer.Deserialize<DatabaseSnapshot>(raw, JsonOptions);
    return snapshot ?? throw new InvalidOperationException($"محتوای فایل JSON '{sourcePath}' نامعتبر یا خالی است.");
  }

  private void SaveUnsafe(DatabaseSnapshot snapshot)
  {
    var json = JsonSerializer.Serialize(snapshot, JsonOptions);
    var tempPath = _runtimePath + ".tmp";
    File.WriteAllText(tempPath, json, Utf8NoBom);
    File.Move(tempPath, _runtimePath, overwrite: true);
  }
}