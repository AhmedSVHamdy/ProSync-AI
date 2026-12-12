using Application.Features.AiTasks.Dtos;
using Application.Features.AiTasks.ServiceContracts;
using Domain.Projects;
using Domain.Users;
using MediatR;

namespace Application.Features.AiTasks.Commands.AiTasks.PreviewBreakdown
{
    // الهدف: يطلّع خطة مشروع بالذكاء الاصطناعي (تصميم + سبرنتات + مهام) من غير ما يحفظ أي حاجة
    public class PreviewBreakdownCommandHandler : IRequestHandler<PreviewBreakdownCommand, ProjectPlanDto>
    {
        private readonly IAiTaskBreakdownService _aiService;      // بيكلّم Gemini
        private readonly IProjectRepository _projectRepository;  // يجيب المشروع
        private readonly IUserRepository _userRepository;        // يجيب الموظفين

        // الـ DI بيدي الكلاس الخدمات اللي محتاجها
        public PreviewBreakdownCommandHandler(
            IAiTaskBreakdownService aiService,
            IProjectRepository projectRepository,
            IUserRepository userRepository)
        {
            _aiService = aiService;
            _projectRepository = projectRepository;
            _userRepository = userRepository;
        }

        public async Task<ProjectPlanDto> Handle(PreviewBreakdownCommand request, CancellationToken cancellationToken)
        {
            // أمان: المشروع لازم يكون موجود وتابع لنفس الشركة
            var project = await _projectRepository.GetByIdAsync(request.ProjectId);
            if (project is null || project.TenantId != request.TenantId)
                throw new InvalidOperationException("المشروع غير موجود.");

            // قايمة أعضاء الفريق اللي الـ AI هيوزّع عليهم
            List<User> teamMembers;

            if (request.TeamMemberIds.Count == 0)
            {
                // المدير ما اختارش حد: خد كل موظفين الشركة المفعّلين
                teamMembers = await _userRepository.GetActiveByTenantIdAsync(request.TenantId, cancellationToken);
            }
            else
            {
                // شيل أي ID متكرر
                var requestedIds = request.TeamMemberIds.Distinct().ToList();
                teamMembers = new List<User>();

                // اتأكد إن كل عضو من نفس الشركة ومفعّل
                foreach (var memberId in requestedIds)
                {
                    var member = await _userRepository.GetByIdAsync(memberId);
                    if (member is not null && member.TenantId == request.TenantId && member.IsActive)
                        teamMembers.Add(member);
                }

                // لو عدد الصالحين أقل من المطلوب، ارفض الطلب بدل ما نتجاهل بصمت
                // (الرسالة عامة عن قصد، عشان ما نكشفش إن الـ ID موجود في شركة تانية)
                if (teamMembers.Count != requestedIds.Count)
                    throw new InvalidOperationException(
                        $"{requestedIds.Count - teamMembers.Count} من الموظفين المحددين غير موجودين أو غير مفعّلين أو لا ينتمون لشركتك.");
            }

            // نحول الأعضاء لاسم وتخصص بس، ده اللي الـ AI محتاجه
            var team = teamMembers.Select(m => (m.Name, m.Specialty)).ToList();

            // (هنا هتتحط خصم حصة الـ AI في الخطوة 7)
            var plan = await _aiService.GeneratePlanAsync(request.Description, team);

            // الـ AI بيرجع أسماء بس: نطابقها بالفريق المتحقق منه، وأي اسم غريب يتحول لـ null
            foreach (var task in plan.Sprints.SelectMany(s => s.Tasks))
            {
                var assignee = string.IsNullOrWhiteSpace(task.SuggestedAssigneeName)
                    ? null
                    : teamMembers.FirstOrDefault(m => m.Name == task.SuggestedAssigneeName);

                task.SuggestedAssigneeId = assignee?.Id;
                task.SuggestedAssigneeName = assignee?.Name;
            }

            return plan;
        }
    }
}