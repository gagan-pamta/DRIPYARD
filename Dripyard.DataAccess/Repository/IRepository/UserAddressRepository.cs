

using Dripyard.DataAccess.Data;
using Dripyard.DataAccess.Repository;
using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;

namespace Ecom_Project_WeekEnd_1.DataAccess.Repository
{
    public class UserAddressRepository:Repository<UserAddress>,IUserAddressRepository
    {
        private readonly ApplicationDbContext _context;
        public UserAddressRepository(ApplicationDbContext context):base(context)
        {
            _context = context;
        }
    }
}
