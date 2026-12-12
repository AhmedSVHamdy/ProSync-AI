using Application.Common.Interfaces;
using Application.Common.Model;
using Application.Features.Notifications.ServiceContracts;
using Application.Features.Tasks.Dto;
using Domain.Notifications;
using Domain.Projects;
using Domain.Sprints;
using Domain.Tasks;
using Domain.Users;
using MediatR;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Application.Features.AiTasks.Commands.AiTasks.ConfirmBreakdown
{
    // الهدف: ياخد الخطة اللي المدير راجعها ويحولها لـ Sprints ومهام محفوظة بمواعيد تسليم،
    // وبعدها يبعت إشعارات داخل التطبيق وإيميل مجمّع لكل عضو
    public class ConfirmBreakdownCommandHandler : IRequestHandler<ConfirmBreakdownCommand, List<TaskItemResponseDto>>
    {
        // عدد ساعات الشغل في اليوم، وعليه بنحسب موعد التسليم
        private const double HoursPerDay = 6;

        private readonly IProjectPlanRepository _planRepository;          // يحفظ السبرنتات والمهام مرة واحدة
        private readonly IUserRepository _userRepository;                 // يجيب بيانات الموظفين
        private readonly IProjectRepository _projectRepository;           // يجيب المشروع
        private readonly INotificationService _notificationService;       // يبعت الإشعارات داخل التطبيق
        private readonly IBackgroundJobService _backgroundJobService;     // يبعت الإيميل في الخلفية (Hangfire)
        private readonly IUserSettingsRepository _userSettingsRepository; // إعدادات الإشعارات لكل عضو

        // الـ DI بيدي الكلاس الخدمات اللي محتاجها
        public ConfirmBreakdownCommandHandler(
            IProjectPlanRepository planRepository,
            IUserRepository userRepository,
            IProjectRepository projectRepository,
            INotificationService notificationService,
            IBackgroundJobService backgroundJobService,
            IUserSettingsRepository userSettingsRepository)
        {
            _planRepository = planRepository;
            _userRepository = userRepository;
            _projectRepository = projectRepository;
            _notificationService = notificationService;
            _backgroundJobService = backgroundJobService;
            _userSettingsRepository = userSettingsRepository;
        }

        // الدالة اللي بتشتغل لما الـ Controller يبعت الـ Command
        public async Task<List<TaskItemResponseDto>> Handle(ConfirmBreakdownCommand request, CancellationToken cancellationToken)
        {
            // أمان: المشروع لازم يكون موجود وتابع لنفس الشركة
            var project = await _projectRepository.GetByIdAsync(request.ProjectId);
            if (project is null || project.TenantId != request.TenantId)
                throw new InvalidOperationException("المشروع غير موجود.");

            // التأكد إن المدير بعت تاريخ بداية
            if (request.StartDate == default)
                throw new InvalidOperationException("حدد تاريخ بداية المشروع.");

            // لازم يكون فيه سبرنتات، وكل واحد له مدة ومهام
            if (request.Sprints.Count == 0 || request.Sprints.Any(s => s.DurationDays <= 0 || s.Tasks.Count == 0))
                throw new InvalidOperationException("كل سبرنت لازم يكون له مدة ومهام.");

            // قوايم بنجمع فيها كل حاجة في الميموري قبل الحفظ
            var sprints = new List<Sprint>();
            var tasks = new List<TaskItem>();
            // كاش للموظفين عشان ما نجيبش نفس الموظف من الداتابيز مرتين
            var users = new Dictionary<Guid, User>();
            // بداية أول سبرنت (التاريخ بس، بتوقيت UTC)
            var sprintStart = DateTime.SpecifyKind(request.StartDate.Date, DateTimeKind.Utc);

            // نلف على السبرنتات بالترتيب
            foreach (var sprintDto in request.Sprints)
            {
                // آخر يوم في السبرنت = البداية + المدة - 1
                var lastDay = sprintStart.AddDays(sprintDto.DurationDays - 1);

                // تجهيز السبرنت (لسه ما اتحفظش)
                var sprint = new Sprint
                {
                    Id = Guid.NewGuid(),
                    TenantId = request.TenantId,
                    ProjectId = project.Id,
                    Title = sprintDto.Title,
                    StartDate = sprintStart,
                    EndDate = EndOfDay(lastDay)
                };
                sprints.Add(sprint);

                // مجموع ساعات كل موظف جوه السبرنت ده
                var hoursByUser = new Dictionary<Guid, double>();

                // نلف على مهام السبرنت
                foreach (var item in sprintDto.Tasks)
                {
                    // مفيش مهمة من غير مسؤول
                    if (item.SuggestedAssigneeId is not Guid userId)
                        throw new InvalidOperationException($"اختر مسؤولاً للمهمة '{item.Title}'.");

                    // مفيش مهمة من غير ساعات
                    if (item.EstimatedHours <= 0)
                        throw new InvalidOperationException($"حدد ساعات للمهمة '{item.Title}'.");

                    // لو الموظف لسه ما اتجابش: هاته واتأكد إنه من نفس الشركة ومفعّل
                    if (!users.TryGetValue(userId, out var user))
                    {
                        user = await _userRepository.GetByIdAsync(userId);
                        if (user is null || user.TenantId != request.TenantId || !user.IsActive)
                            throw new InvalidOperationException("أحد الموظفين المحددين غير موجود أو غير مفعّل.");
                        users[userId] = user;
                    }

                    // ضيف ساعات المهمة على مجموع الموظف
                    var total = hoursByUser.GetValueOrDefault(userId) + item.EstimatedHours;
                    hoursByUser[userId] = total;

                    // احسب يوم التسليم، ولو عدّى آخر السبرنت ارفض الخطة
                    var dueDay = WorkingDay(sprintStart, total);
                    if (dueDay > lastDay)
                        throw new InvalidOperationException(
                            $"ساعات {user.Name} أكبر من مدة '{sprint.Title}'. زوّد المدة أو وزّع المهام.");

                    // تجهيز المهمة وربطها بالسبرنت والموظف
                    tasks.Add(new TaskItem
                    {
                        Id = Guid.NewGuid(),
                        TenantId = request.TenantId,
                        ProjectId = project.Id,
                        SprintId = sprint.Id,
                        AssigneeId = userId,
                        Title = item.Title,
                        Description = item.Description,
                        // حوّل الأولوية من نص لـ enum، ولو غلط خليها Medium
                        Priority = Enum.TryParse<TaskPriority>(item.Priority, true, out var p) ? p : TaskPriority.Medium,
                        Status = TaskStatus.ToDo,
                        PullRequestUrl = string.Empty,
                        CreatedAt = DateTime.UtcNow,
                        LastActivityAt = DateTime.UtcNow,
                        EstimatedHours = item.EstimatedHours,
                        DueDate = EndOfDay(dueDay)
                    });
                }

                // السبرنت اللي بعده يبدأ تاني يوم
                sprintStart = lastDay.AddDays(1);
            }

            // الحفظ الفعلي: كله مع بعض، يا ينجح كله يا يفشل كله
            await _planRepository.SaveAsync(sprints, tasks, cancellationToken);

            // بعد الحفظ بس: إشعار داخل التطبيق لكل مهمة، من غير إيميل فردي
            foreach (var task in tasks)
            {
                await _notificationService.CreateNotificationAsync(
                    userId: task.AssigneeId,
                    tenantId: task.TenantId,
                    type: NotificationType.TaskAssigned,
                    title: "تم تعيين مهمة جديدة لك",
                    message: $"تم إنشاء مهمة '{task.Title}' وتعيينها لك.",
                    taskItemId: task.Id,
                    sendEmail: false);   // الإيميل هيتبعت مجمّع تحت
            }

            // قاموس عشان نجيب اسم السبرنت من الـ Id
            var sprintTitles = sprints.ToDictionary(s => s.Id, s => s.Title);

            // إيميل واحد لكل عضو: نجمع المهام حسب المسؤول
            foreach (var group in tasks.GroupBy(t => t.AssigneeId))
            {
                var user = users[group.Key];

                // احترم إعدادات العضو: لو قافل الإشعارات أو الإيميل ما نبعتش
                var settings = await _userSettingsRepository.GetByUserIdAsync(user.Id);
                if (settings is not null && (!settings.NotificationsEnabled || !settings.EmailNotifications))
                    continue;

                // نحول المهام لبيانات بسيطة للإيميل (أنواع بسيطة عشان Hangfire يخزنها JSON)
                var items = group.Select(t => new AssignedTaskEmailItem
                {
                    SprintTitle = sprintTitles[t.SprintId!.Value],
                    TaskTitle = t.Title,
                    Priority = t.Priority.ToString(),
                    EstimatedHours = t.EstimatedHours,
                    DueDate = t.DueDate
                }).ToList();

                // قيم عادية قبل الـ Enqueue
                var email = user.Email;
                var name = user.Name;
                var projectName = project.Name;   // لو الخاصية اسمها Title غيّرها

                // Hangfire Fire-and-forget: يتبعت في الخلفية من غير ما الـ API يستنى
                _backgroundJobService.Enqueue<IEmailService>(
                    x => x.SendTaskAssignmentEmailAsync(email, name, projectName, items));
            }

            // حوّل المهام لشكل الرد اللي بيرجع للـ Frontend
            return tasks.Select(t => new TaskItemResponseDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                PullRequestUrl = t.PullRequestUrl,
                LastActivityAt = t.LastActivityAt,
                ProjectId = t.ProjectId,
                SprintId = t.SprintId,
                AssigneeId = t.AssigneeId,
                AssigneeName = users[t.AssigneeId].Name,
                EstimatedHours = t.EstimatedHours,
                DueDate = t.DueDate
            }).ToList();
        }

        // يحسب يوم التسليم حسب عدد الساعات، ويتخطى الجمعة والسبت
        private static DateTime WorkingDay(DateTime start, double hours)
        {
            var days = (int)Math.Ceiling(hours / HoursPerDay); // الساعات = كام يوم شغل
            var date = start.AddDays(-1);                      // نبدأ من قبل أول يوم
            while (days > 0)
            {
                date = date.AddDays(1);
                // نعد اليوم بس لو مش إجازة
                if (date.DayOfWeek is not (DayOfWeek.Friday or DayOfWeek.Saturday))
                    days--;
            }
            return date;
        }

        // يرجع آخر لحظة في اليوم، يعني التسليم متاح لحد نهاية اليوم
        private static DateTime EndOfDay(DateTime day) => day.AddDays(1).AddTicks(-1);
    }
}