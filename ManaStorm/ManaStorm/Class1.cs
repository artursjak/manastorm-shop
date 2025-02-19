using ManaStorm.Data;
using Microsoft.EntityFrameworkCore;

namespace ManaStorm;

public class Class1
{
    private MyDbContext _dbContext = new MyDbContext();
    public void Test()
    {
        var cardType = new Models.CardType();
        var cardColor = new Models.CardColor();
        var format = new Models.Format();
        var migration = new Models.Migration();
    }
}
