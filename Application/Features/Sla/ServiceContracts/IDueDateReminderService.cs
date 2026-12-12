using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Sla.ServiceContracts
{
    public interface IDueDateReminderService
    {
        // يبعت تذكير لصاحب كل مهمة عدّى موعدها
        Task SendOverdueRemindersAsync();
    }
}
