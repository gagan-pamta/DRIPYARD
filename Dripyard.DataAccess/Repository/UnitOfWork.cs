using Dripyard.DataAccess.Data;
using Dripyard.DataAccess.Repository.IRepository;
using Ecom_Project_WeekEnd_1.DataAccess.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dripyard.DataAccess.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
            Category = new CategoryRepository(context);
            Brand = new BrandRepository(context);
            Product =new ProductRepository(context);
            Company = new ComapnyRepository(context);
            ApplicationUser = new ApplicationUserRepository(context);
            ShoppingCart = new ShoppingCartRepository(context);
            OrderHeader = new OrderHeaderRepository(context);
            OrderDetail = new OrderDetailRepository(context);
            UserAddress = new UserAddressRepository(context);
        }
        public void Save()
        {
            _context.SaveChanges();
        }
        public ICategoryRepository Category { private set; get; }
        public IBrandRepository Brand { private set; get; }
        public IProductRepository Product { private set; get; }
        public ICompanyRepository Company { private set; get; }
        public IApplicationUserRepository ApplicationUser { private set; get; }
        public IShoppingCartRepository ShoppingCart { private set; get; }
        public IOrderHeaderRepository OrderHeader { private set; get; }
        public IOrderDetailRepository OrderDetail { private set; get; }
        public IUserAddressRepository UserAddress { private set; get; }
    }
}
