using Dripyard.DataAccess.Data;
using Dripyard.DataAccess.Repository.IRepository;
using Dripyard.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dripyard.DataAccess.Repository
{
    public class ComapnyRepository:Repository<Company>,ICompanyRepository
    {
        private readonly ApplicationDbContext _context;
        public ComapnyRepository(ApplicationDbContext context):base(context)
        {
            _context = context;
        }
    }
}
