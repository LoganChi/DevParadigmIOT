using DevParadigm.Interface;
using DevParadigm.IOT.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace DevParadigm.IOT.TestRunner.Mocks
{
    public class MockLoadingRepository : IRepository<LoadingTask, Guid>
    {
        // IWriteOnlyRepository implementation
        public Task AddAsync(LoadingTask entity, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task AddRangeAsync(IEnumerable<LoadingTask> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(LoadingTask entity, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdatePartialAsync(Guid id, Dictionary<string, object> updateProperties, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task DeleteRangeAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

        // IReadOnlyRepository implementation
        public Task<LoadingTask?> GetByIdAsync(Guid id, bool useReadDb = true, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<LoadingTask?>(null);
        }

        public Task<LoadingTask?> GetFirstOrDefaultAsync(
            Expression<Func<LoadingTask, bool>> predicate, 
            bool useReadDb = true, 
            Func<IQueryable<LoadingTask>, IQueryable<LoadingTask>>? include = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<LoadingTask?>(null);
        }

        public Task<(List<LoadingTask> Items, int TotalCount)> GetPagedListAsync(
            Expression<Func<LoadingTask, bool>>? predicate, 
            int pageIndex, 
            int pageSize, 
            Func<IQueryable<LoadingTask>, IOrderedQueryable<LoadingTask>>? orderBy = null, 
            bool useReadDb = true, 
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult((new List<LoadingTask>(), 0));
        }

        public Task<int> CountAsync(Expression<Func<LoadingTask, bool>>? predicate = null, bool useReadDb = true, CancellationToken cancellationToken = default)
        {
             return Task.FromResult(0);
        }

        public IQueryable<LoadingTask> Query(bool useReadDb = true)
        {
            return new List<LoadingTask>().AsQueryable();
        }
    }
}