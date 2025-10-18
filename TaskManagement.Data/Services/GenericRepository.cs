using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
using TaskManagement.Data.Repositories;
using System.Data.Entity.Infrastructure;


namespace TaskManagement.Data.Services
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly TaskManagementEntities _ctx;
        protected readonly DbSet<T> _set;

        public GenericRepository(TaskManagementEntities ctx)
        {
            _ctx = ctx;
            _set = _ctx.Set<T>();
        }

        public IEnumerable<T> GetAll() => _set.ToList();

        // ⭐ متد اضافه برای Include
        public IEnumerable<T> GetAllIncluding(params Expression<Func<T, object>>[] includeProperties)
        {
            IQueryable<T> query = _set;

            foreach (var includeProperty in includeProperties)
            {
                query = query.Include(includeProperty);
            }

            return query.ToList();
        }

        public T GetById(int id) => _set.Find(id);

        public void Insert(T entity) => _set.Add(entity);

        // ⭐ نسخه اصلاح‌شده متد Update
        public void Update(T entity)
        {
            var entry = _ctx.Entry(entity);
            if (entry.State == EntityState.Detached)
            {
                var attachedEntity = _set.Find(GetPrimaryKeyValue(entity));
                if (attachedEntity != null)
                {
                    // رکورد موجود → مقداردهی مجدد
                    _ctx.Entry(attachedEntity).CurrentValues.SetValues(entity);
                }
                else
                {
                    // اگر در کانتکست نبود → Attach کن
                    _set.Attach(entity);
                    entry.State = EntityState.Modified;
                }
            }
        }

        public void Delete(int id)
        {
            var e = _set.Find(id);
            if (e != null) _set.Remove(e);
        }

        public void Save() => _ctx.SaveChanges();

        // ⭐ متد کمکی برای گرفتن کلید اصلی
        private object GetPrimaryKeyValue(T entity)
        {
            var objectContext = ((IObjectContextAdapter)_ctx).ObjectContext;
            var set = objectContext.CreateObjectSet<T>();
            var keyName = set.EntitySet.ElementType.KeyMembers
                             .Select(k => k.Name).First();

            var property = typeof(T).GetProperty(keyName);
            return property.GetValue(entity, null);
        }

        public IEnumerable<T> Find(Expression<Func<T, bool>> predicate)
        {
            return _set.Where(predicate);
        }
    }
}
