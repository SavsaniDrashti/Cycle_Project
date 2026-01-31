using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;

namespace Cycle_Project.Models
{
    public class ApplicationDbContext
    {
        public DbSet<Notification> Notifications { get; set; }

    }
}