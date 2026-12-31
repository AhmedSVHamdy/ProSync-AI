using Application.Common.Interfaces;
using Application.Features.GitHub.ServiceContracts;
using Application.Features.Notifications.ServiceContracts;
using Application.Features.Tasks.Dto;
using Domain.Notifications;
using Domain.Projects;
using Domain.Tasks;
using Domain.Users;
using System.Text.Json;
using TaskStatus = Domain.Tasks.TaskStatus;

namespace Infrastructure.Services
{
    public class GitHubWebhookService : IGitHubWebhookService
    {
        private readonly ITaskItemRepository _taskItemRepository;
        private readonly IUserRepository _userRepository;
        private readonly ITaskNotifier _taskNotifier;
        private readonly INotificationService _notificationService;

        private readonly IProjectRepository _projectRepository;

        public GitHubWebhookService(
            ITaskItemRepository taskItemRepository,
            IUserRepository userRepository,
            ITaskNotifier taskNotifier,
            INotificationService notificationService,
            IProjectRepository projectRepository)
        {
            _taskItemRepository = taskItemRepository;
            _userRepository = userRepository;
            _taskNotifier = taskNotifier;
            _notificationService = notificationService;
            _projectRepository = projectRepository;
        }

        public async Task HandlePullRequestEventAsync(string rawPayload)
        {
            using var doc = JsonDocument.Parse(rawPayload);
            var root = doc.RootElement;

            var action = root.GetProperty("action").GetString();
            var prElement = root.GetProperty("pull_request");
            var prUrl = prElement.GetProperty("html_url").GetString();

            if (string.IsNullOrEmpty(prUrl))
                return;

            var task = await _taskItemRepository.GetByPullRequestUrlAsync(prUrl);
            if (task is null)
                return;

            switch (action)
            {
                case "opened":
                    await NotifyManagersAsync(
                        task,
                        title: "تم فتح Pull Request جديد",
                        message: $"تم فتح PR للمهمة '{task.Title}'، والمهمة ما زالت قيد التنفيذ (InProgress).");
                    break;

                case "synchronize":
                case "reopened":
                    task.Status = TaskStatus.Review;
                    task.LastActivityAt = DateTime.UtcNow;
                    await _taskItemRepository.UpdateAsync(task);

                    await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));

                    await NotifyManagersAsync(
                        task,
                        title: "مهمة جاهزة للمراجعة",
                        message: $"تم رفع تحديث جديد على PR الخاص بالمهمة '{task.Title}' وتم تحويلها إلى Review.");
                    break;

                case "closed":
                    var isMerged = prElement.GetProperty("merged").GetBoolean();
                    if (isMerged)
                        await MarkTaskAsCompletedAsync(task);
                    else
                        await MoveTaskBackToInProgressAsync(task, "تم إغلاق PR بدون دمج، رجعت المهمة إلى InProgress.");
                    break;
            }
        }

        public async Task HandlePullRequestReviewEventAsync(string rawPayload)
        {
            using var doc = JsonDocument.Parse(rawPayload);
            var root = doc.RootElement;

            var reviewState = root.GetProperty("review").GetProperty("state").GetString();
            if (reviewState != "changes_requested")
                return;

            var prUrl = root.GetProperty("pull_request").GetProperty("html_url").GetString();
            if (string.IsNullOrEmpty(prUrl))
                return;

            var task = await _taskItemRepository.GetByPullRequestUrlAsync(prUrl);
            if (task is null)
                return;

            var reviewElement = root.GetProperty("review");
            var reviewComment = reviewElement.TryGetProperty("body", out var bodyProp) && bodyProp.ValueKind == JsonValueKind.String
                ? bodyProp.GetString() ?? "لا توجد ملاحظات مكتوبة."
                : "لا توجد ملاحظات مكتوبة.";

            if (task.Status != TaskStatus.Done)
            {
                task.Status = TaskStatus.InProgress;
                task.LastActivityAt = DateTime.UtcNow;
                await _taskItemRepository.UpdateAsync(task);
                await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));
            }

            await _notificationService.CreateNotificationAsync(
                userId: task.AssigneeId,
                tenantId: task.TenantId,
                type: NotificationType.TaskStatusChanged,
                title: "طلب تعديلات على الكود",
                message: $"المراجع طلب تعديلات على مهمتك '{task.Title}' ورجعت إلى InProgress: {reviewComment}",
                taskItemId: task.Id);
        }

        private async Task MarkTaskAsCompletedAsync(TaskItem task)
        {
            task.Status = TaskStatus.Done;
            task.LastActivityAt = DateTime.UtcNow;
            await _taskItemRepository.UpdateAsync(task);

            await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));

            await _notificationService.CreateNotificationAsync(
                userId: task.AssigneeId,
                tenantId: task.TenantId,
                type: NotificationType.PullRequestMerged,
                title: "تم إغلاق المهمة تلقائياً",
                message: $"تم دمج Pull Request الخاص بالمهمة '{task.Title}' وتم تحديث حالتها إلى Done.",
                taskItemId: task.Id);
        }

        private async Task MoveTaskBackToInProgressAsync(TaskItem task, string message)
        {
            task.Status = TaskStatus.InProgress;
            task.LastActivityAt = DateTime.UtcNow;
            await _taskItemRepository.UpdateAsync(task);

            await _taskNotifier.NotifyTaskStatusChangedAsync(task.ProjectId, MapToDto(task));

            await _notificationService.CreateNotificationAsync(
                userId: task.AssigneeId,
                tenantId: task.TenantId,
                type: NotificationType.TaskStatusChanged,
                title: "مطلوب تعديلات على مهمتك",
                message: $"{message} ({task.Title})",
                taskItemId: task.Id);
        }

        private async Task NotifyManagersAsync(TaskItem task, string title, string message)
        {
            var users = await _userRepository.GetAllByTenantIdAsync(task.TenantId);
            var managers = users.Where(u =>
                string.Equals(u.Role, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(u.Role, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase));

            foreach (var manager in managers)
            {
                await _notificationService.CreateNotificationAsync(
                    userId: manager.Id,
                    tenantId: task.TenantId,
                    type: NotificationType.TaskStatusChanged,
                    title: title,
                    message: message,
                    taskItemId: task.Id);
            }
        }

        private static TaskItemResponseDto MapToDto(TaskItem task)
        {
            return new TaskItemResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Status = task.Status,
                PullRequestUrl = task.PullRequestUrl,
                LastActivityAt = task.LastActivityAt,
                ProjectId = task.ProjectId,
                SprintId = task.SprintId,
                AssigneeId = task.AssigneeId
            };
        }
        // يعالج حدث push القادم من GitHub ويطبق استراتيجية المطابقة ذات المستويات التلاتة
        public async Task HandlePushEventAsync(string rawPayload)
        {
            // 1. تحليل JSON الـ payload القادم من GitHub
            using var doc = JsonDocument.Parse(rawPayload);
            var root = doc.RootElement;

            // استخراج اسم البرانش من "refs/heads/feat/ps-12-login" -> "feat/ps-12-login"
            var refValue = root.TryGetProperty("ref", out var refProp) ? refProp.GetString() : null;
            if (string.IsNullOrWhiteSpace(refValue) || !refValue.StartsWith("refs/heads/"))
                return; // نتجاهل أحداث الـ tags أو أي ref مش برانش

            var branchName = refValue["refs/heads/".Length..].Trim();

            // استخراج رابط الريبو لمطابقته مع المشروع في قاعدة البيانات
            var repoUrl = root.TryGetProperty("repository", out var repoProp) &&
                          repoProp.TryGetProperty("html_url", out var urlProp)
                ? urlProp.GetString()?.Trim()
                : null;

            if (string.IsNullOrWhiteSpace(repoUrl))
                return;

            // استخراج اسم مرسل الـ push (للتوثيق والإشعارات فقط، وليس لتعديل المهام عشوائياً)
            var senderLogin = root.TryGetProperty("sender", out var senderProp) &&
                              senderProp.TryGetProperty("login", out var loginProp)
                ? loginProp.GetString()?.Trim()
                : "unknown";

            // تجميع رسائل الـ commits للبحث فيها عن TaskKey (مثل PS-12)
            var commitMessages = new List<string>();
            if (root.TryGetProperty("commits", out var commitsProp) && commitsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var commit in commitsProp.EnumerateArray())
                {
                    if (commit.TryGetProperty("message", out var msgProp) && msgProp.ValueKind == JsonValueKind.String)
                    {
                        var msg = msgProp.GetString();
                        if (!string.IsNullOrWhiteSpace(msg))
                            commitMessages.Add(msg);
                    }
                }
            }

            // 2. إيجاد المشروع المرتبط بالـ RepositoryUrl (وتحديد TenantId الخاص به)
            // ملاحظة: لو كان عندك IProjectRepository أضفه في الـ constructor ومرره هنا
            var project = await _projectRepository.GetByRepositoryUrlAsync(repoUrl);
            if (project is null)
                return; // الريبو غير مربوط بأي مشروع في ProSync

            // ---------------------------------------------------------
            // المستوى الأول (أعلى دقة): مطابقة صريحة بـ GitHubBranchName
            // ---------------------------------------------------------
            var matchedTask = await _taskItemRepository.GetByProjectAndBranchNameAsync(
                project.TenantId,
                project.Id,
                branchName);

            // ---------------------------------------------------------
            // المستوى الثاني (دقة عالية): البحث عن TaskKey في البرانش أو الكوميتات
            // بشرط تطابق مهمة واحدة فقط داخل نفس المشروع (لتجنب اللبس)
            // ---------------------------------------------------------
            if (matchedTask is null)
            {
                var candidateKeys = ExtractTaskKeys(branchName, commitMessages);
                if (candidateKeys.Count > 0)
                {
                    var projectTasks = await _taskItemRepository.GetByProjectWithTaskKeysAsync(
                        project.TenantId,
                        project.Id);

                    var keyMatches = projectTasks
                        .Where(t => !string.IsNullOrWhiteSpace(t.TaskKey) &&
                                    candidateKeys.Contains(t.TaskKey.Trim().ToUpperInvariant()))
                        .ToList();

                    // لا نعتمد المطابقة إلا لو كانت مهمة واحدة بالضبط
                    if (keyMatches.Count == 1)
                        matchedTask = keyMatches[0];
                }
            }

            // ---------------------------------------------------------
            // المستوى الثالث (حماية ضد العشوائية): لا يوجد ربط واضح
            // لا نغيّر حالة أي مهمة ولا نلمس أي سبرنت؛ نكتفي بإشعار للمديرين
            // ---------------------------------------------------------
            if (matchedTask is null)
            {
                // نبحث عن يوزر يطابق GitHubUsername لو أردنا ذكر اسمه في الرسالة
                var users = await _userRepository.GetAllByTenantIdAsync(project.TenantId);
                var matchedUser = users.FirstOrDefault(u =>
                    !string.IsNullOrWhiteSpace(u.GitHubUsername) &&
                    string.Equals(u.GitHubUsername.Trim(), senderLogin, StringComparison.OrdinalIgnoreCase));

                var actorLabel = matchedUser is not null ? $"{matchedUser.Name} (@{senderLogin})" : $"@{senderLogin}";

                // إرسال إشعار معلوماتي فقط للمديرين بوجود push غير مربوط بمهمة
                var managers = users.Where(u =>
                    string.Equals(u.Role, UserRole.Owner.ToString(), StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(u.Role, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase));

                foreach (var manager in managers)
                {
                    await _notificationService.CreateNotificationAsync(
                        userId: manager.Id,
                        tenantId: project.TenantId,
                        type: NotificationType.TaskStatusChanged,
                        title: "Push غير مربوط بمهمة",
                        message: $"قام {actorLabel} برفع كود على البرانش '{branchName}' في المشروع '{project.Name}' بدون ربطه بمهمة (لم يتم تعديل أي مهمة).",
                        taskItemId: null);
                }

                return;
            }

            // 3. حماية إضافية: لو المهمة منتهية بالفعل (Done) لا نرجعها للخلف من push عادي
            if (matchedTask.Status == TaskStatus.Done)
                return;

            // 4. تحديث المهمة المطابقة فقط إلى Review وإبلاغ الواجهة والمديرين
            matchedTask.Status = TaskStatus.Review;
            matchedTask.LastActivityAt = DateTime.UtcNow;
            await _taskItemRepository.UpdateAsync(matchedTask);

            await _taskNotifier.NotifyTaskStatusChangedAsync(matchedTask.ProjectId, MapToDto(matchedTask));

            await NotifyManagersAsync(
                matchedTask,
                title: "مهمة جاهزة للمراجعة (Push)",
                message: $"تم رفع كود بواسطة @{senderLogin} على البرانش '{branchName}' وتم تحويل المهمة '{matchedTask.Title}' إلى Review.");
        }

        // يستخرج أكواد المهام المحتملة (مثل PS-12 أو PROJ-104) من اسم البرانش ورسائل الـ commits
        private static HashSet<string> ExtractTaskKeys(string branchName, IEnumerable<string> commitMessages)
        {
            var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pattern = new System.Text.RegularExpressions.Regex(@"\b[A-Z]{2,10}-\d+\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            // فحص اسم البرانش أولاً
            foreach (System.Text.RegularExpressions.Match match in pattern.Matches(branchName))
                results.Add(match.Value.ToUpperInvariant());

            // فحص رسائل الـ commits
            foreach (var message in commitMessages)
            {
                foreach (System.Text.RegularExpressions.Match match in pattern.Matches(message))
                    results.Add(match.Value.ToUpperInvariant());
            }

            return results;
        }

    }
}
