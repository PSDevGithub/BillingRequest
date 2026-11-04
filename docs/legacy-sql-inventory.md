# Legacy SQL leltár

Forrás: Billingrequest.sql. Csak szöveges elemzés; SQL nem lett végrehajtva.

A státusz az új rendszer bizonyított készültségét jelzi. A céloszlop az alkalmazásrétegbeli kiváltás gazdáját és a még szükséges munkát rögzíti.

| Típus | Objektum | Forrás | Státusz | Cél / készültség |
|---|---|---:|---|---|
| FUNCTION | dbo.FillingWithZeros | [L329](../../../Billingrequest.sql#L329) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.fillSeniorPlanningDataForInvoice_WithResurce | [L363](../../../Billingrequest.sql#L363) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| FUNCTION | dbo.fillSeniorPlanningDataForInvoice_WithResurce_2 | [L503](../../../Billingrequest.sql#L503) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| FUNCTION | dbo.GetCurrencyRate | [L644](../../../Billingrequest.sql#L644) | Hianyzik | Currency/master-data adapter; pending parity |
| FUNCTION | dbo.GetMaxResource | [L681](../../../Billingrequest.sql#L681) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.GetSeniorPlanningCurrencyChangeRate | [L701](../../../Billingrequest.sql#L701) | Hianyzik | Currency/master-data adapter; pending parity |
| FUNCTION | dbo.GetSeniorPlanningCurrencyChangeRate_2 | [L769](../../../Billingrequest.sql#L769) | Hianyzik | Currency/master-data adapter; pending parity |
| FUNCTION | dbo.getSeniorPlanningDataForInvoice | [L803](../../../Billingrequest.sql#L803) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| FUNCTION | dbo.getSeniorPlanningDataForInvoice_WithResurce | [L934](../../../Billingrequest.sql#L934) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| FUNCTION | dbo.GetSeniorPlanningPeriod | [L1034](../../../Billingrequest.sql#L1034) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| FUNCTION | dbo.getSortedRulesByIDForAssistant_new_DELETABLE | [L1060](../../../Billingrequest.sql#L1060) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.SpecifingInvoiceDayByRule | [L1145](../../../Billingrequest.sql#L1145) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| FUNCTION | dbo.splitstring | [L1229](../../../Billingrequest.sql#L1229) | Hianyzik | Application query/policy; pending parity |
| TABLE | dbo.InvoiceHeader | [L1260](../../../Billingrequest.sql#L1260) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.InvoiceBody | [L1329](../../../Billingrequest.sql#L1329) | Hianyzik | Data mapping required; no source data copied |
| FUNCTION | dbo.GetFormsByResponsibles_DELETABLE | [L1368](../../../Billingrequest.sql#L1368) | Hianyzik | Master-data and scoped authorization adapters; pending |
| TABLE | dbo.StatusHistory | [L1422](../../../Billingrequest.sql#L1422) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.view_BillingFormReport | [L1442](../../../Billingrequest.sql#L1442) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| FUNCTION | dbo.GetJobNumbersForUser | [L1494](../../../Billingrequest.sql#L1494) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.GetBillingFormReportForUser | [L1527](../../../Billingrequest.sql#L1527) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| TABLE | dbo.tbl_RuleStatusHistory | [L1578](../../../Billingrequest.sql#L1578) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.ic_RuleActulaAndFollowingStatus | [L1596](../../../Billingrequest.sql#L1596) | Hianyzik | Application query/policy; pending parity |
| TABLE | dbo.tbl_RuleBody | [L1650](../../../Billingrequest.sql#L1650) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.ActiveJobsOnRule | [L1674](../../../Billingrequest.sql#L1674) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_SalesImportNavision | [L1689](../../../Billingrequest.sql#L1689) | Hianyzik | Application query/policy; pending parity |
| TABLE | dbo.tbl_RuleFrequency | [L1719](../../../Billingrequest.sql#L1719) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.tbl_RuleHeader | [L1741](../../../Billingrequest.sql#L1741) | Hianyzik | Data mapping required; no source data copied |
| FUNCTION | dbo.fn_ListOfFollowingInvoiceDateByRuleByDate | [L1779](../../../Billingrequest.sql#L1779) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| VIEW | dbo.TSPS_Currency_Rates | [L1824](../../../Billingrequest.sql#L1824) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | dbo.PS_Currency_Rates | [L1838](../../../Billingrequest.sql#L1838) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | dbo.AAPS_Currency_Rates | [L1859](../../../Billingrequest.sql#L1859) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | dbo.BillingCurrencyDataFor_SeniorPlanning | [L1872](../../../Billingrequest.sql#L1872) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | dbo.view_JobKeyManagers_DELETABLE | [L1938](../../../Billingrequest.sql#L1938) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.fn_InvoicesToBeGeneratedAnyDay | [L1959](../../../Billingrequest.sql#L1959) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.ic_ListOfFollowingInvoiceDateByRule | [L1984](../../../Billingrequest.sql#L1984) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| VIEW | dbo.ic_InvoicesToBeGeneratedToday | [L2026](../../../Billingrequest.sql#L2026) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_JobKeyResponsibles_new_DELETABLE | [L2042](../../../Billingrequest.sql#L2042) | Hianyzik | Master-data and scoped authorization adapters; pending |
| TABLE | dbo.CountryNames | [L2076](../../../Billingrequest.sql#L2076) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.TSPS_Customers | [L2095](../../../Billingrequest.sql#L2095) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_JobListHistoryBase | [L2151](../../../Billingrequest.sql#L2151) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | job.view_JobIDResponsiblesWithName | [L2183](../../../Billingrequest.sql#L2183) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_JobIDWithJobIDResponsibles_final | [L2239](../../../Billingrequest.sql#L2239) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_JobKeyResponsiblesFinal_Historical | [L2306](../../../Billingrequest.sql#L2306) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.PS_Customers | [L2345](../../../Billingrequest.sql#L2345) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.AAPS_Customers | [L2391](../../../Billingrequest.sql#L2391) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_FormCurrenciesForControlling_DELETABLE | [L2459](../../../Billingrequest.sql#L2459) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_JobIDResponsibles_final | [L2485](../../../Billingrequest.sql#L2485) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_JobKeyResponsiblesToRules_new_DELETABLE | [L2545](../../../Billingrequest.sql#L2545) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_NotificationCreatedData_DELETABLE | [L2576](../../../Billingrequest.sql#L2576) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| VIEW | dbo.view_RuleCurrenciesForControlling_DELETABLE | [L2613](../../../Billingrequest.sql#L2613) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_reportGroupByData | [L2649](../../../Billingrequest.sql#L2649) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| VIEW | dbo.view_RuleResponsiblesByJobID | [L2698](../../../Billingrequest.sql#L2698) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.getReportByCustomerID | [L2754](../../../Billingrequest.sql#L2754) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| FUNCTION | dbo.GetPersonManagers | [L2793](../../../Billingrequest.sql#L2793) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.getSortedBillingsByID_DELETABLE | [L2831](../../../Billingrequest.sql#L2831) | Hianyzik | Application query/policy; pending parity |
| TABLE | dbo.tbl_SentBRFormsToClient | [L2859](../../../Billingrequest.sql#L2859) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.view_InvoiceIsseSentOnTime | [L2881](../../../Billingrequest.sql#L2881) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.GetSeniorsByManagerID | [L2904](../../../Billingrequest.sql#L2904) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.getSortedBillingsByIDForAssistant_DELETABLE | [L2925](../../../Billingrequest.sql#L2925) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_JobKeyResponsibles_new_new_DELETABLE | [L2968](../../../Billingrequest.sql#L2968) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_InvoiceIsseSentOnTimeWithSource | [L3005](../../../Billingrequest.sql#L3005) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_JobKeyResponsibles_final_DELETABLE | [L3032](../../../Billingrequest.sql#L3032) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.CheckRuleExist | [L3074](../../../Billingrequest.sql#L3074) | Hianyzik | Application query/policy; pending parity |
| TABLE | dbo.Statuses | [L3105](../../../Billingrequest.sql#L3105) | Hianyzik | Data mapping required; no source data copied |
| FUNCTION | dbo.getAllForms_phase2 | [L3132](../../../Billingrequest.sql#L3132) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_JobKeyResponsiblesData | [L3233](../../../Billingrequest.sql#L3233) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.getCurrenciesForControlling_DELETABLE | [L3287](../../../Billingrequest.sql#L3287) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.getCurrenciesForControllingInForms_DELETABLE | [L3333](../../../Billingrequest.sql#L3333) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.ListOfExactInvoiceDateByRule | [L3369](../../../Billingrequest.sql#L3369) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| FUNCTION | dbo.getSortedRulesByIDForAssistant_DELETABLE | [L3391](../../../Billingrequest.sql#L3391) | Hianyzik | Application query/policy; pending parity |
| TABLE | dbo.RoleType | [L3451](../../../Billingrequest.sql#L3451) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.UserRole | [L3475](../../../Billingrequest.sql#L3475) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_RegisteredUsers | [L3499](../../../Billingrequest.sql#L3499) | Hianyzik | Master-data and scoped authorization adapters; pending |
| TABLE | dbo.tbl_RuleStatus | [L3511](../../../Billingrequest.sql#L3511) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.view_JobsWithRulesAndJobStatus | [L3529](../../../Billingrequest.sql#L3529) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_KPI_MissedBillingsFromReport | [L3569](../../../Billingrequest.sql#L3569) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| TABLE | dbo.tbl_RuleHeaderHistory | [L3592](../../../Billingrequest.sql#L3592) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.tbl_RuleDeadlineFlag | [L3624](../../../Billingrequest.sql#L3624) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.view_RuleHeaderHistory | [L3646](../../../Billingrequest.sql#L3646) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.fn_KPI_MissedBillingsFromReport | [L3677](../../../Billingrequest.sql#L3677) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| TABLE | dbo.tbl_RuleBodyHistory | [L3706](../../../Billingrequest.sql#L3706) | Hianyzik | Data mapping required; no source data copied |
| VIEW | dbo.view_RuleBodyHistory | [L3731](../../../Billingrequest.sql#L3731) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_invoiceCalendarNeedJobsWithResponsibles | [L3743](../../../Billingrequest.sql#L3743) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.getAllEmailForms_phase2 | [L3766](../../../Billingrequest.sql#L3766) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| VIEW | dbo.view_JobKeyResponsibles_DELETABLE | [L3853](../../../Billingrequest.sql#L3853) | Hianyzik | Master-data and scoped authorization adapters; pending |
| TABLE | dbo.InvoiceAttachments | [L3878](../../../Billingrequest.sql#L3878) | Hianyzik | Data mapping required; no source data copied |
| FUNCTION | dbo.getAllPostForms_phase2 | [L3901](../../../Billingrequest.sql#L3901) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.getSortedBillingsByIDForAssistant_phase2 | [L3973](../../../Billingrequest.sql#L3973) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.getAllRules_phase2 | [L4109](../../../Billingrequest.sql#L4109) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.getSortedRulesByIDForAssistant_new_phase2 | [L4217](../../../Billingrequest.sql#L4217) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_allRuleDataForControlling | [L4309](../../../Billingrequest.sql#L4309) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.GetLogs | [L4430](../../../Billingrequest.sql#L4430) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.GetMailData | [L4457](../../../Billingrequest.sql#L4457) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| FUNCTION | dbo.getAllRules_DELATABLE | [L4559](../../../Billingrequest.sql#L4559) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.ic_ListOfFollowingInvoiceDateByRuleMinusTwoWeeks | [L4621](../../../Billingrequest.sql#L4621) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| VIEW | dbo.BR_FromsWithResponsiblesAndPositions | [L4655](../../../Billingrequest.sql#L4655) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_JobKeyResponsiblesToRules_DELETABLE | [L4695](../../../Billingrequest.sql#L4695) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.view_JobsWithRules | [L4727](../../../Billingrequest.sql#L4727) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.GetRuleByID | [L4769](../../../Billingrequest.sql#L4769) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.GetJobsByRuleID | [L4813](../../../Billingrequest.sql#L4813) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.GetBillingFormReportForAdmin | [L4851](../../../Billingrequest.sql#L4851) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| FUNCTION | dbo.ListOfExactInvoiceDateByRule_Date | [L4903](../../../Billingrequest.sql#L4903) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| VIEW | dbo.view_loadedBillings | [L4932](../../../Billingrequest.sql#L4932) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_JobIDResponsibles_DELETABLE | [L4951](../../../Billingrequest.sql#L4951) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.CheckFormExist | [L4969](../../../Billingrequest.sql#L4969) | Atvezetve | BillingService.CheckName; implemented for new schema |
| FUNCTION | dbo.getAllForms_DELETABLE | [L4999](../../../Billingrequest.sql#L4999) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.getAllEmailForms_DELETABLE | [L5032](../../../Billingrequest.sql#L5032) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| FUNCTION | dbo.getAllPostForms_DELETABLE | [L5064](../../../Billingrequest.sql#L5064) | Hianyzik | Application query/policy; pending parity |
| FUNCTION | dbo.getFormsByFileName | [L5099](../../../Billingrequest.sql#L5099) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.ic_InvoicesToBeGeneratedLast9Days | [L5127](../../../Billingrequest.sql#L5127) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_BRForms_ByCentralEmailSending | [L5200](../../../Billingrequest.sql#L5200) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| VIEW | dbo.view_JobsWithRulesAndJobStatusForSharepointOnline | [L5245](../../../Billingrequest.sql#L5245) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.UserMapping | [L5288](../../../Billingrequest.sql#L5288) | Hianyzik | Master-data and scoped authorization adapters; pending |
| FUNCTION | dbo.InvoicesFromFirstEnableRules | [L5306](../../../Billingrequest.sql#L5306) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| VIEW | dbo.AAPS_Currency | [L5354](../../../Billingrequest.sql#L5354) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | dbo.AAPS_Dimesion_BUDGET_CAT | [L5392](../../../Billingrequest.sql#L5392) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.AAPS_Dimesion_JobNum | [L5420](../../../Billingrequest.sql#L5420) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.AAPS_Payment_Terms | [L5447](../../../Billingrequest.sql#L5447) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.AAPS_Resource | [L5469](../../../Billingrequest.sql#L5469) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.AAPS_UnitofMeasure | [L5486](../../../Billingrequest.sql#L5486) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.AAPS_VATPostingGroup | [L5497](../../../Billingrequest.sql#L5497) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.getAllManager | [L5521](../../../Billingrequest.sql#L5521) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.PS_Currency | [L5535](../../../Billingrequest.sql#L5535) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | dbo.PS_Dimension_BUDGET_CAT | [L5552](../../../Billingrequest.sql#L5552) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.PS_Dimension_JobNum | [L5568](../../../Billingrequest.sql#L5568) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.PS_Payment_Terms | [L5583](../../../Billingrequest.sql#L5583) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.PS_Resource | [L5602](../../../Billingrequest.sql#L5602) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.PS_UnitofMeasure | [L5616](../../../Billingrequest.sql#L5616) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.PS_VATPostingGroup | [L5628](../../../Billingrequest.sql#L5628) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.SeniorPlanningIncomeActualPlanByResourceCode | [L5644](../../../Billingrequest.sql#L5644) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| VIEW | dbo.SeniorPlanningIncomeActualPlanByResourceCode2 | [L5663](../../../Billingrequest.sql#L5663) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| VIEW | dbo.SeniorPlanningMarginPlanActual | [L5689](../../../Billingrequest.sql#L5689) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| VIEW | dbo.TR_Months | [L5703](../../../Billingrequest.sql#L5703) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.TSPS_Currency | [L5729](../../../Billingrequest.sql#L5729) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | dbo.TSPS_Dimesion_BUDGET_CAT | [L5743](../../../Billingrequest.sql#L5743) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.TSPS_Dimesion_JobNum | [L5759](../../../Billingrequest.sql#L5759) | Hianyzik | Master-data and scoped authorization adapters; pending |
| VIEW | dbo.TSPS_Payment_Terms | [L5774](../../../Billingrequest.sql#L5774) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.TSPS_Resource | [L5796](../../../Billingrequest.sql#L5796) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.TSPS_UnitofMeasure | [L5814](../../../Billingrequest.sql#L5814) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.TSPS_VATPostingGroup | [L5829](../../../Billingrequest.sql#L5829) | Hianyzik | Application query/policy; pending parity |
| VIEW | dbo.view_CurrencyHistoriesSeniorPlanning | [L5853](../../../Billingrequest.sql#L5853) | Hianyzik | Currency/master-data adapter; pending parity |
| VIEW | wb.view_NotificationType | [L5874](../../../Billingrequest.sql#L5874) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| TABLE | dbo.InvoiceBody_Staging | [L5885](../../../Billingrequest.sql#L5885) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.InvoiceBodyAdminCost | [L5920](../../../Billingrequest.sql#L5920) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.InvoiceBodyAdminCostHistory | [L5946](../../../Billingrequest.sql#L5946) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.InvoiceBodyHistory | [L5972](../../../Billingrequest.sql#L5972) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.InvoiceHeader_backup20190903 | [L6011](../../../Billingrequest.sql#L6011) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.InvoiceHeader_Staging | [L6071](../../../Billingrequest.sql#L6071) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.InvoiceHeaderHistory | [L6136](../../../Billingrequest.sql#L6136) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.SeniorPlanningForecast | [L6205](../../../Billingrequest.sql#L6205) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| TABLE | dbo.SentBRFormsToClient_Staging | [L6223](../../../Billingrequest.sql#L6223) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.SharepointTest | [L6241](../../../Billingrequest.sql#L6241) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.tbl_BillingDispatchAdmin | [L6255](../../../Billingrequest.sql#L6255) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| TABLE | dbo.tbl_InvoiceDispatchEvidence | [L6277](../../../Billingrequest.sql#L6277) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| TABLE | dbo.tbl_KPI_Log | [L6315](../../../Billingrequest.sql#L6315) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| TABLE | dbo.tbl_kpi_Report_JobNumberExceptionAtPeriodValidation | [L6336](../../../Billingrequest.sql#L6336) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| TABLE | dbo.tbl_SeniorPlanningIncomeActualPlanByResourceCode2 | [L6351](../../../Billingrequest.sql#L6351) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| TABLE | dbo.tbl_SentBRFormsToClient_NEW | [L6381](../../../Billingrequest.sql#L6381) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.tbl_SentBRFormsToClient_Test | [L6401](../../../Billingrequest.sql#L6401) | Hianyzik | Data mapping required; no source data copied |
| TABLE | dbo.VATCodes | [L6422](../../../Billingrequest.sql#L6422) | Hianyzik | Data mapping required; no source data copied |
| TABLE | wb.tbl_Notification | [L6447](../../../Billingrequest.sql#L6447) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| PROCEDURE | dbo.clearBillingData | [L6525](../../../Billingrequest.sql#L6525) | Elhagyasra javasolt | No destructive replacement; retention policy requires separate design |
| PROCEDURE | dbo.get_BR_KPI_DATA | [L6545](../../../Billingrequest.sql#L6545) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| PROCEDURE | dbo.get_BR_KPI_DATA_Full | [L6724](../../../Billingrequest.sql#L6724) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| PROCEDURE | dbo.get_BR_KPI_DATA_Full_NEW | [L6919](../../../Billingrequest.sql#L6919) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| PROCEDURE | dbo.get_BR_KPI_DATA_Full_Separated | [L7070](../../../Billingrequest.sql#L7070) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| PROCEDURE | dbo.get_BR_KPI_DATA_Full_Separated_Refreshed | [L7216](../../../Billingrequest.sql#L7216) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| PROCEDURE | dbo.getSpDataForBilling | [L7354](../../../Billingrequest.sql#L7354) | Hianyzik | SeniorPlanning adapter and application calculations; pending |
| PROCEDURE | dbo.getSpDataForBilling_WithCurrency | [L7459](../../../Billingrequest.sql#L7459) | Hianyzik | Currency/master-data adapter; pending parity |
| PROCEDURE | dbo.getSpDataForBillingResurceCode_WithCurrency | [L7588](../../../Billingrequest.sql#L7588) | Hianyzik | Currency/master-data adapter; pending parity |
| PROCEDURE | dbo.getSpDataForBillingResurceCode_WithCurrency_2 | [L7837](../../../Billingrequest.sql#L7837) | Hianyzik | Currency/master-data adapter; pending parity |
| PROCEDURE | dbo.removeOldHistories | [L8145](../../../Billingrequest.sql#L8145) | Elhagyasra javasolt | No destructive replacement; retention policy requires separate design |
| PROCEDURE | dbo.sendMails | [L8161](../../../Billingrequest.sql#L8161) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| PROCEDURE | dbo.sp_CreateInvoiceFromRule | [L8216](../../../Billingrequest.sql#L8216) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| PROCEDURE | dbo.sp_CreateInvoiceFromRule_Daily | [L8556](../../../Billingrequest.sql#L8556) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| PROCEDURE | dbo.sp_CreateInvoiceFromRule_Daily_CheckJobStatus | [L8602](../../../Billingrequest.sql#L8602) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| PROCEDURE | dbo.sp_CreateInvoiceFromRule_SpecificDay | [L8646](../../../Billingrequest.sql#L8646) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| PROCEDURE | dbo.sp_GenerateCalendarRuleFromInvoice | [L8691](../../../Billingrequest.sql#L8691) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| PROCEDURE | dbo.sp_GetCalendarJobs_DELETABLE | [L8928](../../../Billingrequest.sql#L8928) | Hianyzik | Master-data and scoped authorization adapters; pending |
| PROCEDURE | dbo.sp_GetImportedBillings | [L8956](../../../Billingrequest.sql#L8956) | Hianyzik | Application query/policy; pending parity |
| PROCEDURE | dbo.sp_GetRulesByStaffId_DELETABLE | [L8980](../../../Billingrequest.sql#L8980) | Hianyzik | Master-data and scoped authorization adapters; pending |
| PROCEDURE | dbo.sp_GetTodayFormGeneratorRules | [L9026](../../../Billingrequest.sql#L9026) | Hianyzik | Application query/policy; pending parity |
| PROCEDURE | dbo.sp_InvoicesFromFirstEnableRules | [L9117](../../../Billingrequest.sql#L9117) | Reszleges | RecurrencePolicy/BillingService.Generate; partial, explicit new calendar semantics |
| PROCEDURE | dbo.sp_KPI_MissedBillingsFromReport | [L9197](../../../Billingrequest.sql#L9197) | Reszleges | Application reporting; basic invoice report implemented, legacy reports pending |
| PROCEDURE | dbo.sp_MissedBillingsNotification | [L9238](../../../Billingrequest.sql#L9238) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| PROCEDURE | dbo.sp_MissedBillingsNotification_NCH | [L9392](../../../Billingrequest.sql#L9392) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| PROCEDURE | dbo.updateLoadedBilling_ByID | [L9554](../../../Billingrequest.sql#L9554) | Hianyzik | Application query/policy; pending parity |
| PROCEDURE | dbo.updateLoadedBillings | [L9575](../../../Billingrequest.sql#L9575) | Hianyzik | Application query/policy; pending parity |
| PROCEDURE | dbo.usp_BillingDispatchExportBody | [L9620](../../../Billingrequest.sql#L9620) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| PROCEDURE | dbo.usp_BillingDispatchExportHeader | [L9651](../../../Billingrequest.sql#L9651) | Hianyzik | Application dispatch/outbox and external adapter; pending |
| PROCEDURE | dbo.usp_BillingDispatchExportSent | [L9676](../../../Billingrequest.sql#L9676) | Hianyzik | Application dispatch/outbox and external adapter; pending |
