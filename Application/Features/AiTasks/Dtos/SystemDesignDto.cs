using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.AiTasks.Dtos
{
    public class SystemDesignDto
    {
        public string Summary { get; set; } = string.Empty;          // وصف مختصر للمعمارية
        public List<string> Components { get; set; } = [];           // المكونات (API, DB, Cache...)
        public string DataFlow { get; set; } = string.Empty;         // تدفق البيانات بين المكونات
    }
}
