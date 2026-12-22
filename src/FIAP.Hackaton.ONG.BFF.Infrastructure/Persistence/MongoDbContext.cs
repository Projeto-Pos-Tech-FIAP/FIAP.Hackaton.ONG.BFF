using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Persistence;

public sealed class MongoDbContext
{
    public const string CampanhasCollection = "campanhas";
    public const string DoacoesCollection = "doacoes";
    public const string DoadoresCollection = "doadores";

    public MongoDbContext(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        Database = client.GetDatabase(options.Value.Database);
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<CampanhaResumo> Campanhas => Database.GetCollection<CampanhaResumo>(CampanhasCollection);

    public IMongoCollection<DoacaoResumo> Doacoes => Database.GetCollection<DoacaoResumo>(DoacoesCollection);

    public IMongoCollection<DoadorResumo> Doadores => Database.GetCollection<DoadorResumo>(DoadoresCollection);
}
