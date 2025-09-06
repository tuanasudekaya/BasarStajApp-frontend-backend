using System.Threading.Tasks;

namespace BasarStajApp.Repositories.Interfaces
{
    public interface IUnitOfWork
    {
        IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class;
        Task<int> CompleteAsync();
        void Dispose();
    }
}

