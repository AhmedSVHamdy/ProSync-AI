using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Model
{
    // بيانات مهمة واحدة جوه الإيميل (أنواع بسيطة بس، عشان Hangfire يقدر يخزنها كـ JSON)
    public class AssignedTaskEmailItem
    {
        public string SprintTitle { get; set; } = string.Empty;   // اسم السبرنت اللي المهمة تحته
        public string TaskTitle { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public double? EstimatedHours { get; set; }               // تقدير الساعات
        public DateTime? DueDate { get; set; }                    // موعد التسليم
    }
}
