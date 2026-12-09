using AutoMapper;
using DataAccess.Entities;
using Models;

namespace DataAccess
{
    public class ApplicationMapperProfile:Profile
    {
        public ApplicationMapperProfile()
        {
           
            CreateMap<Conversation, ConversationDto>();
            CreateMap<ConversationParticipant, ConversationParticipantDto>();

            // من User إلى UserDto
            CreateMap<User, UserDto>();
            CreateMap<Message, MessageDto>()
               .ForMember(d => d.SenderName, opt => opt.MapFrom(s => s.Sender != null ? s.Sender.FullName : null))
               .ForMember(d => d.SenderAvatar, opt => opt.MapFrom(s => s.Sender != null ? s.Sender.AvatarUrl : null))
               .ForMember(d => d.ReplyToSenderName, opt => opt.MapFrom(s => s.ReplyToMessage != null && s.ReplyToMessage.Sender != null ? s.ReplyToMessage.Sender.FullName : null))
               .ForMember(d => d.ReplyToContent, opt => opt.MapFrom(s => s.ReplyToMessage != null && !s.ReplyToMessage.IsDeleted ? s.ReplyToMessage.Content : null));
            // من User إلى UserListDto
            CreateMap<User, UserListDto>();

            // من CreateUserDto إلى User
            CreateMap<UserDto, User>()
                .ForMember(dest => dest.Password, opt => opt.Ignore()) // يتم تعيين كلمة المرور بشكل منفصل
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.Id, opt => opt.Ignore()); // الـ ID يتم توليده تلقائياً

            // من UpdateUserDto إلى User
            CreateMap<UpdateUserDto, User>()
                .ForMember(dest => dest.Password, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.ModifiedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<TeacherDto,Teacher>().ReverseMap();
            CreateMap<Teacher, TeacherDto>();

            CreateMap<CoursePdfDto, CoursePdf>().ReverseMap();
            CreateMap<CoursePdf, CoursePdfDto>();

            CreateMap<CourseDto, Course>().ReverseMap();
            CreateMap<Course, CourseDto>();

            CreateMap<TeacherCourseDto, TeacherCourse>().ReverseMap();
            CreateMap<TeacherCourse, TeacherCourseDto>();

            CreateMap<BalanceDto, Balance>().ReverseMap();
            CreateMap<Balance, BalanceDto>();

            CreateMap<BalanceTransactionDto, BalanceTransaction>().ReverseMap();
            CreateMap<BalanceTransaction, BalanceTransactionDto>();
          
            CreateMap<CourseRegistrationDto, CourseRegistration>().ReverseMap();          
            CreateMap<CourseRegistration, CourseRegistrationDto>();
          
            CreateMap<TeacherGradeAssignmentDto, TeacherGradeAssignment>().ReverseMap();          
            CreateMap<TeacherGradeAssignment, TeacherGradeAssignmentDto>();
          
            CreateMap<CourseVideoDto, CourseVideo>().ReverseMap();          
            CreateMap<CourseVideo, CourseVideoDto>();
          
            CreateMap<PointsCodeDto, PointsCode>().ReverseMap();          
            CreateMap<PointsCode, PointsCodeDto>();
        }
    }
}
