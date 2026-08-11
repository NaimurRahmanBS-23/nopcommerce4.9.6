using AutoMapper;
using Nop.Core.Domain.Localization;
using Nop.Core.Infrastructure.Mapper;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.Core;
using NopStation.Plugin.Misc.Core.Areas.Admin.Models.SMS;
using NopStation.Plugin.Misc.Core.Domains.SMS;
using NopStation.Plugin.Misc.Core.Services.SMS;

namespace NopStation.Plugin.Misc.Core.Areas.Admin.Infrastructure;

public class MapperConfiguration : Profile, IOrderedMapperProfile
{
    #region Ctor

    public MapperConfiguration()
    {
        CreateMap<SmsTemplate, SmsTemplateModel>()
            .ForMember(model => model.AllowedTokens, options => options.Ignore());
        CreateMap<SmsTemplateModel, SmsTemplate>()
            .ForMember(entity => entity.Name, options => options.Ignore());

        CreateMap<QueuedSms, QueuedSmsModel>()
            .ForMember(model => model.CreatedOn, options => options.Ignore())
            .ForMember(model => model.SentOn, options => options.Ignore());
        CreateMap<QueuedSmsModel, QueuedSms>()
            .ForMember(entity => entity.CreatedOnUtc, options => options.Ignore())
            .ForMember(entity => entity.SentOnUtc, options => options.Ignore());

        CreateMap<ISmsPlugin, SmsProviderModel>()
            .ForMember(model => model.FriendlyName, options => options.MapFrom(plugin => plugin.PluginDescriptor.FriendlyName))
            .ForMember(model => model.SystemName, options => options.MapFrom(plugin => plugin.PluginDescriptor.SystemName))
            .ForMember(model => model.DisplayOrder, options => options.MapFrom(plugin => plugin.PluginDescriptor.DisplayOrder));

        CreateMap<CoreLocaleResourceModel, LocaleStringResource>()
            .ForMember(entity => entity.LanguageId, options => options.Ignore());

        CreateMap<NopStationCoreSettings, ConfigurationModel>()
            .ForMember(model => model.AvailableCustomerRoles, options => options.Ignore());
        CreateMap<ConfigurationModel, NopStationCoreSettings>();

        CreateMap<SmsSettings, SmsSettingsModel>();
        CreateMap<SmsSettingsModel, SmsSettings>();
    }

    #endregion

    #region Properties

    public int Order => 1;

    #endregion
}
