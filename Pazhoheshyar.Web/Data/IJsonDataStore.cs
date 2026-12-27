using Pazhoheshyar.Web.Models;

namespace Pazhoheshyar.Web.Data;

public interface IJsonDataStore
{
  T Read<T>(Func<DatabaseSnapshot, T> reader);
  T ExecuteWrite<T>(Func<DatabaseSnapshot, (bool Persist, T Result)> operation);
  void ResetToSeed();
  string GetRawJson();
}