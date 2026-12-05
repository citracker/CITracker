using Datalayer.Interfaces;
using DataRepository;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Shared;
using Shared.DTO;
using Shared.Enumerations;
using Shared.ExternalModels;
using Shared.Implementations;
using Shared.Interfaces;
using Shared.Models;
using Shared.Utilities;
using Stripe;
using System.Data;
using System.Data.Common;
using System.Net;
using System.Runtime.InteropServices.Marshalling;
using Subscription = Shared.Models.Subscription;

namespace Datalayer.Implementations
{
    public class SubscriptionManager : BaseManager, ISubscriptionManager
    {
        private readonly ILogger<SubscriptionManager> _logger;
        private readonly IMemoryCache _memoryCache;
        private readonly IMemoryCacheManager _memoryCacheManager;
        private readonly IGenericManager _genManager;

        public SubscriptionManager(ILogger<SubscriptionManager> logger, IRepository repository, IAppSettingsManager AppSettingsManager, IMemoryCache memoryCache, IMemoryCacheManager memoryCacheManager, IGenericManager genManager) : base (AppSettingsManager)
        {
            _logger = logger;
            _repository = repository;
            _connection = AppSettingsManager;
            _memoryCache = memoryCache;
            _memoryCacheManager = memoryCacheManager;
            _genManager = genManager;
        }

        public async Task<ResponseHandler<SubscriptionPlan>> GetAllSubscriptionPlans()
        {
            try
            {
                ResponseHandler<SubscriptionPlan> subsPlan = null;
                //if (!_memoryCache.TryGetValue("SubscriptionPlans", out ResponseHandler<SubscriptionPlan> subsPlan))
                //{
                    using var dbConnection = await OpenConnectionAsync();
                    var resi = await _repository.GetListAsync<SubscriptionPlan>(dbConnection,
                        "Select * from SubscriptionPlan where IsActive = 1", CommandType.Text);

                    if (resi.Any())
                    {

                        subsPlan = await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                        {
                StatusCode = (int)HttpStatusCode.OK,
                Message = "Successful",
                Result = resi
                        });

                        //await _memoryCacheManager.SetCache("SubscriptionPlans", subsPlan);
                        return await Task.FromResult(subsPlan);
                    }
                    else
                    {
                        return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                        {
                StatusCode = (int)HttpStatusCode.NotFound,
                Message = "Record not found"
                        });
                    }
                //}

                //return await Task.FromResult(subsPlan);

            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetAllSubscriptionPlans)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        public async Task<ResponseHandler<Organization>> GetOrganizationByTenantId(string tenantId)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<Organization>(dbConnection,
                    "Select * from Organization where tenantId = @tId", new
                    {
                        tId = tenantId
                    }, CommandType.Text);

                if (resi != null)
                {

                    return await Task.FromResult(new ResponseHandler<Organization>
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Message = "Successful",
                        SingleResult = resi
                    });
                }
                else
                {
                    return await Task.FromResult(new ResponseHandler<Organization>
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Record not found"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetOrganizationByTenantId)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<Organization>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        private async Task<ResponseHandler<Organization>> GetOrganizationById(int Id)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<Organization>(dbConnection,
                    "Select * from Organization where Id = @id", new
                    {
                        id = Id
                    }, CommandType.Text);

                if (resi != null)
                {

                    return await Task.FromResult(new ResponseHandler<Organization>
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Message = "Successful",
                        SingleResult = resi
                    });
                }
                else
                {
                    return await Task.FromResult(new ResponseHandler<Organization>
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Record not found"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetOrganizationById)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<Organization>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        public async Task<ResponseHandler<OrganizationSubscription>> GetOrganizationDetails(string tenantId)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<OrganizationSubscription>(dbConnection,
                    "SELECT o.Id AS OrganizationId, o.Provider, s.SubscriptionPlanId, s.Status as SubscriptionStatus, s.PaymentSubscriptionId, s.PaymentCustomerId, sp.Name as SubscriptionName, sp.PriceId, CAST(s.StartDate AS DATETIME) AS StartDate, CAST(s.EndDate AS DATETIME) AS EndDate, s.SeatsPurchased as NumberOfLicences, COUNT(u.Id) AS NumberOfUsedLicences, s.CancelAtPeriodEnd FROM Organization o INNER JOIN Subscription s ON o.SubscriptionId = s.Id INNER JOIN SubscriptionPlan sp ON s.SubscriptionPlanId = sp.Id LEFT JOIN CIUser u ON u.OrganizationId = o.Id AND u.IsActive = 1 WHERE o.TenantId = @tid GROUP BY o.Id, o.Provider, s.SubscriptionPlanId, s.Status, s.StartDate, s.EndDate, s.PaymentSubscriptionId, s.PaymentCustomerId, sp.Name, sp.PriceId, s.SeatsPurchased, s.CancelAtPeriodEnd", new
                    {
                        tid = tenantId
                    }, CommandType.Text); //AND s.Status in ('ACTIVE', 'TRIALING') 

                if (resi != null)
                {
                    return await Task.FromResult(new ResponseHandler<OrganizationSubscription>
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Message = "Successful",
                        SingleResult = resi
                    });
                }
                else
                {
                    return await Task.FromResult(new ResponseHandler<OrganizationSubscription>
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Record not found"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetOrganizationSubscription)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<OrganizationSubscription>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        public async Task<ResponseHandler<OrganizationSubscription>> GetOrganizationSubscription(string tenantId)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<OrganizationSubscription>(dbConnection,
                    "SELECT o.Id AS OrganizationId, o.Provider, s.SubscriptionPlanId, s.Status as SubscriptionStatus, s.PaymentSubscriptionId, s.PaymentCustomerId, sp.Name as SubscriptionName, sp.PriceId, CAST(s.StartDate AS DATETIME) AS StartDate, CAST(s.EndDate AS DATETIME) AS EndDate, s.SeatsPurchased as NumberOfLicences, COUNT(u.Id) AS NumberOfUsedLicences, s.CancelAtPeriodEnd FROM Organization o INNER JOIN Subscription s ON o.SubscriptionId = s.Id INNER JOIN SubscriptionPlan sp ON s.SubscriptionPlanId = sp.Id LEFT JOIN CIUser u ON u.OrganizationId = o.Id AND u.IsActive = 1 WHERE o.TenantId = @tid AND s.Status in ('ACTIVE', 'TRIALING') GROUP BY o.Id, o.Provider, s.SubscriptionPlanId, s.Status, s.StartDate, s.EndDate, s.PaymentSubscriptionId, s.PaymentCustomerId, sp.Name, sp.PriceId, s.SeatsPurchased, s.CancelAtPeriodEnd", new
                    {
                        tid = tenantId
                    }, CommandType.Text);

                if (resi != null)
                {
                    return await Task.FromResult(new ResponseHandler<OrganizationSubscription>
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Message = "Successful",
                        SingleResult = resi
                    });
                }
                else
                {
                    return await Task.FromResult(new ResponseHandler<OrganizationSubscription>
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Record not found"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetOrganizationSubscription)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<OrganizationSubscription>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        public async Task UpdateOrganizationSubscription(long orgId, string stripeCustomerId, string stripeSubscriptionId, string subStatus, long adminUser)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<Subscription>(dbConnection,
                    "SELECT * from Subscription where OrganizationId = @oid", new
                    {
                        oid = orgId
                    }, CommandType.Text);

                if (resi != null)
                {
                    resi.Status = subStatus;
                    resi.PaymentCustomerId = stripeCustomerId;
                    resi.PaymentSubscriptionId = stripeSubscriptionId;
                    resi.LastUpdatedBy = adminUser;
                    resi.LastUpdatedDate = DateTime.UtcNow;

                    var updRes = await _repository.UpdateAsync(dbConnection, resi);
                    _logger.LogInformation($"Subscription update for orgId {orgId} was successful. Result: {updRes}");
                }
                else
                {
                    _logger.LogInformation($"Couldn't fetch Subscription information for orgId {orgId}.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscription)} - {JsonConvert.SerializeObject(ex)}");
            }
        }

        public async Task<ResponseHandler> UpdateOrganizationSubscriptionPlan(string paymentSubscriptionId, int newPlanId)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();

                var sub = await _repository.GetAsync<Subscription>(dbConnection,
                    "SELECT TOP 1 * FROM Subscription WHERE PaymentSubscriptionId = @pid",
                    new { pid = paymentSubscriptionId },
                    CommandType.Text);

                if (sub == null)
                {
                    return new ResponseHandler
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Subscription not found."
                    };
                }

                sub.SubscriptionPlanId = newPlanId;
                sub.LastUpdatedDate = DateTime.UtcNow;

                var updated = await _repository.UpdateAsync(dbConnection, sub);
                if (!updated)
                {
                    return new ResponseHandler
                    {
                        StatusCode = (int)HttpStatusCode.ExpectationFailed,
                        Message = "Could not update subscription plan."
                    };
                }

                _logger.LogInformation($"Subscription {paymentSubscriptionId} plan updated locally to {newPlanId}. " +
                                       $"Awaiting webhook confirmation.");

                return new ResponseHandler
                {
                    StatusCode = (int)HttpStatusCode.OK,
                    Message = "Plan updated locally."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscriptionPlan)} - {JsonConvert.SerializeObject(ex)}");
                return new ResponseHandler
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occurred"
                };
            }
        }

        public async Task UpdateOrganizationSubscriptionFromEvent(int clientReferenceId, string stripeCustomerId, string subscriptionId, string subscriptionStatus)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<Subscription>(dbConnection,
                    "SELECT * from Subscription where OrganizationId = @oid and PaymentCustomerId = @pid", new
                    {
                        oid = clientReferenceId,
                        pid = stripeCustomerId
                    }, CommandType.Text);

                if (resi != null)
                {
                    if(!resi.Status.ToLower().Equals("active"))
                        resi.Status = subscriptionStatus;
                    resi.PaymentCustomerId = stripeCustomerId;
                    resi.PaymentSubscriptionId = subscriptionId;
                    resi.LastUpdatedDate = DateTime.UtcNow;

                    var updRes = await _repository.UpdateAsync(dbConnection, resi);
                    _logger.LogInformation($"Subscription update for orgId {clientReferenceId} is now {subscriptionStatus}. Result: {updRes}");
                }
                else
                {
                    _logger.LogInformation($"Couldn't fetch Subscription information for orgId {clientReferenceId}.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscriptionFromEvent)} - {JsonConvert.SerializeObject(ex)}");
            }
        }

        public async Task UpdateOrganizationSubscriptionFromUpdatedEvent(string subscriptionId, string stripeCustomerId, DateTime? startDate, DateTime? endDate, string priceId, string subscriptionStatus, DateTime? trialStart, DateTime? trialEnd, long quantity, bool cancelAtPeriodEnd)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<Subscription>(dbConnection, "SELECT * from Subscription where PaymentCustomerId = @cid OR PaymentSubscriptionId = @sid", new
                    {
                        sid = subscriptionId,
                        cid = stripeCustomerId
                    }, CommandType.Text);

                if (resi != null)
                {
                    resi.PaymentSubscriptionId = subscriptionId;
                    resi.StartDate = startDate.Value;
                    resi.EndDate = quantity > 1 ? endDate.Value.AddYears((int)(quantity - 1)) : endDate.Value;
                    resi.Status = Utils.MapStripeStatus(subscriptionStatus);
                    resi.LastUpdatedDate = DateTime.UtcNow;
                    resi.TrialStartUtc = trialStart;
                    resi.TrialEndUtc = trialEnd;
                    resi.CancelAtPeriodEnd = cancelAtPeriodEnd;

                    //fetch subscriptionPlan for this subscription.
                    var subPlan = await _repository.GetAsync<SubscriptionPlan>(dbConnection,
                        "SELECT * from SubscriptionPlan where Id = @subId", new
                        {
                            subId = resi.SubscriptionPlanId
                        }, CommandType.Text);

                    if (subPlan != null)
                    {
                        if(subPlan.PriceId != priceId)
                        {
                            _logger.LogInformation($"Subscription plan priceId {priceId} does not match with the one on record for subscriptionId {subscriptionId}. Fetching subscription plan with priceId {priceId}.");
                            var subPlanWithPrice = await _repository.GetAsync<SubscriptionPlan>(dbConnection,
                                "SELECT * from SubscriptionPlan where PriceId = @pId", new
                                {
                                    pId = priceId
                                }, CommandType.Text);
                            if(subPlanWithPrice != null)
                            {
                                resi.SubscriptionPlanId = subPlanWithPrice.Id;
                                _logger.LogInformation($"Subscription plan with priceId {priceId} has Id {subPlanWithPrice.Id}. Updating subscription plan for subscriptionId {subscriptionId} to {subPlanWithPrice.Id}.");
                            }
                            else
                            {
                                _logger.LogInformation($"Couldn't fetch subscription plan with priceId {priceId}. Subscription plan update for subscriptionId {subscriptionId} will be skipped.");
                            }
                        }

                        resi.SeatsPurchased = subPlan.NumberOfLicences;
                    }
                    else
                    {
                        _logger.LogInformation($"Couldn't fetch subscription plan with Id {resi.SubscriptionPlanId} for Organization Id {resi.OrganizationId}.");
                    }

                    var updRes = await _repository.UpdateAsync(dbConnection, resi);
                    _logger.LogInformation($"Subscription update for SubscriptionId {subscriptionId} is now {subscriptionStatus}. Result: {updRes}");
                }
                else
                {
                    _logger.LogInformation($"Couldn't fetch Subscription information for SubscriptionId {subscriptionId}.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscriptionFromUpdatedEvent)} - {JsonConvert.SerializeObject(ex)}");
            }
        }


        public async Task UpdateOrganizationSubscriptionFromDeletedEvent(string subscriptionId, string subscriptionStatus)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<Subscription>(dbConnection,
                    "SELECT * from Subscription where PaymentSubscriptionId = @psid", new {psid = subscriptionId}, CommandType.Text);

                if (resi != null)
                {
                    resi.Status = subscriptionStatus;
                    resi.Status = subscriptionStatus;
                    resi.LastUpdatedDate = DateTime.UtcNow;

                    var updRes = await _repository.UpdateAsync(dbConnection, resi);
                    _logger.LogInformation($"Subscription update for SubscriptionId {subscriptionId} is now {subscriptionStatus}. Result: {updRes}");
                }
                else
                {
                    _logger.LogInformation($"Couldn't fetch Subscription information for SubscriptionId {subscriptionId}.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscriptionFromDeletedEvent)} - {JsonConvert.SerializeObject(ex)}");
            }
        }

        public async Task<ResponseHandler<SubscriptionPlan>> GetSubscriptionPlanById(int id)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<SubscriptionPlan>(dbConnection,
                    "Select * from SubscriptionPlan where Id = @subId", new
                    {
                        subId = id
                    }, CommandType.Text);

                if (resi != null)
                {

                    return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Message = "Successful",
                        SingleResult = resi
                    });
                }
                else
                {
                    return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Record not found"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetSubscriptionPlanById)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        public async Task<ResponseHandler<SubscriptionPlan>> GetDefaultSubscriptionPlan()
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<SubscriptionPlan>(dbConnection,
                    "Select top(1) * from SubscriptionPlan where NumberOfLicences > 10 and NumberOfLicences < 250", CommandType.Text);

                if (resi != null)
                {

                    return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Message = "Successful",
                        SingleResult = resi
                    });
                }
                else
                {
                    return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Record not found"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetDefaultSubscriptionPlan)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        public async Task<ResponseHandler<SubscriptionPlan>> GetSubscriptionPlanByMarketPlaceId(string id)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();
                var resi = await _repository.GetAsync<SubscriptionPlan>(dbConnection,
                    "Select * from SubscriptionPlan where PlanId = @subId", new
                    {
                        subId = id
                    }, CommandType.Text);

                if (resi != null)
                {

                    return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Message = "Successful",
                        SingleResult = resi
                    });
                }
                else
                {
                    return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                    {
                        StatusCode = (int)HttpStatusCode.NotFound,
                        Message = "Record not found"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(GetSubscriptionPlanByMarketPlaceId)} - {JsonConvert.SerializeObject(ex)}");

                return await Task.FromResult(new ResponseHandler<SubscriptionPlan>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
        }

        public async Task<ResponseHandler<Organization>> RegisterOrganizationSubscription(Organization org, CIUser usr, Subscription sub)
        {
            using var dbConnection = await OpenConnectionAsync();
            
            using var dbTransaction = dbConnection.BeginTransaction();

            //TODO. Check for duplicate
            try
            {
                //create organisation
                org.Id = (int) _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.OrganizationTable).Result;
                org.CreatedBy = org.Id;
                var orgRes = await _repository.InsertAsync(dbConnection, org, dbTransaction);

                //create organisation user
                usr.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.CIUserTable);
                usr.OrganizationId = org.Id;
                usr.CreatedBy = org.Id;
                usr.IsActive = true;
                var usrRes =  await _repository.InsertAsync(dbConnection, usr, dbTransaction);

                //create subscription record
                sub.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.SubscriptionTable);
                sub.OrganizationId = org.Id;
                sub.CreatedBy = org.Id;
                var subRes = await _repository.InsertAsync(dbConnection, sub, dbTransaction);

                org.IsSubscribed = false;
                org.SubscriptionId = sub.Id;
                var ordUpdRes = await _repository.UpdateAsync(dbConnection, org, dbTransaction);

                var audit = ModelBuilder.BuildAuditLog("Organization Created", $"{org.Name} was registered.", org.AdminEmailAddress);
                audit.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.AuditLogTable);
                var auditRes = await _repository.InsertAsync(dbConnection, audit, dbTransaction);

                var audit1 = ModelBuilder.BuildAuditLog("Admin User Created", $"{org.Name} admin user was registered.", org.AdminEmailAddress);
                audit1.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.AuditLogTable);
                var audit1Res = await _repository.InsertAsync(dbConnection, audit1, dbTransaction);

                dbTransaction.Commit();

                return new ResponseHandler<Organization>
                {
                    StatusCode = (int) HttpStatusCode.OK,
                    Message = "Organization registration was successful",
                    SingleResult = new Organization
                    {
                        Id = org.Id
                    }
                };
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                // Duplicate admin email insert detected
                return await Task.FromResult(new ResponseHandler<Organization>
                {
                    StatusCode = (int)HttpStatusCode.ExpectationFailed,
                    Message = "Admin Email Exists"
                });
            }
            catch (Exception ex)
            {
                dbTransaction.Rollback();
                _logger.LogError($"Exception at {nameof(RegisterOrganizationSubscription)} - {JsonConvert.SerializeObject(ex)}");
                return new ResponseHandler<Organization>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                };
            }
            finally
            {
                dbConnection.Close();
            }
        }

        //public async Task<ResponseHandler<Organization>> UpdateOrganizationSubscriptionFromPaymentSuceededEvent(string subscriptionId, string stripeCustomerId, DateTime? startDate, DateTime? endDate, string subscriptionStatus, decimal amount, string provider, string invoiceId, string paymentIntentId)
        //{
        //                using var dbConnection = await OpenConnectionAsync();
        //    
        //    using var dbTransaction = dbConnection.BeginTransaction();
        //    try
        //    {

        //        var resi = await _repository.GetAsync<Subscription>(dbConnection,
        //            "SELECT * from Subscription where PaymentSubscriptionId = @psid and PaymentCustomerId = @pid", new
        //            {
        //                psid = subscriptionId,
        //                pid = stripeCustomerId
        //            }, CommandType.Text, dbTransaction);

        //        if (resi != null)
        //        {
        //            resi.StartDate = (DateTime)startDate;
        //            resi.EndDate = (DateTime)endDate;
        //            resi.Status = subscriptionStatus;
        //            resi.LastUpdatedDate = DateTime.UtcNow;

        //            var updRes = await _repository.UpdateAsync(dbConnection, resi, dbTransaction);
        //            _logger.LogInformation($"Subscription update for SubscriptionId {subscriptionId} is now {subscriptionStatus}. Result: {updRes}");

        //            //create payment object for this subscription
        //            var pay = new Payment
        //            {
        //                Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.PaymentTable),
        //                Amount = amount,
        //                Provider = provider,
        //                Reference = $"{invoiceId}||{paymentIntentId}" ,
        //                SubscriptionId = resi.Id,
        //                DateCreated = DateTime.UtcNow,
        //                OrganizationId = resi.OrganizationId,
        //                CreatedBy = resi.OrganizationId
        //            };

        //            var payRes = await _repository.InsertAsync(dbConnection, pay, dbTransaction);

        //            var org = await GetOrganizationById(Convert.ToInt32(resi.OrganizationId));

        //            //update subscription status as true                    
        //            org.SingleResult.IsSubscribed = true;

        //            _logger.LogInformation($"Organization's ({org.SingleResult.Name}) update Result is. Result: {await _repository.UpdateAsync(dbConnection, org.SingleResult, dbTransaction)}");

        //            var audit2 = ModelBuilder.BuildAuditLog("Payment Made", $"{org.SingleResult.Name} made a subscription payment.", org.SingleResult.AdminEmailAddress);
        //            audit2.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.AuditLogTable);
        //            var audit2Res = await _repository.InsertAsync(dbConnection, audit2, dbTransaction);

        //            _logger.LogInformation($"Organization's ({org.SingleResult.Name}) Subscription update for SubscriptionId {subscriptionId} is now {subscriptionStatus}. Result: {payRes}");

        //            dbTransaction.Commit();

        //            return org;
        //        }
        //        else
        //        {
        //            _logger.LogInformation($"Couldn't fetch Subscription information for SubscriptionId {subscriptionId}.");
        //            return await Task.FromResult(new ResponseHandler<Organization>
        //            {
        //                StatusCode = (int)HttpStatusCode.ExpectationFailed,
        //                Message = "Couldn't fetch Subscription information for SubscriptionId {subscriptionId}."
        //            });
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        dbTransaction.Rollback();
        //        _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscriptionFromPaymentSuceededEvent)} - {JsonConvert.SerializeObject(ex)}");
        //        return await Task.FromResult(new ResponseHandler<Organization>
        //        {
        //            StatusCode = (int)HttpStatusCode.InternalServerError,
        //            Message = "An error occured"
        //        });
        //    }
        //    finally
        //    {
        //        dbConnection.Close();
        //    }
        //}

        public async Task<ResponseHandler<Organization>> UpdateOrganizationSubscriptionFromPaymentSuceededEvent(string subscriptionId, string stripeCustomerId, DateTime? startDate, DateTime? endDate, DateTime? trialStartDate, DateTime? trialEndDate, string subscriptionStatus, decimal amount, string provider, string invoiceId, string paymentIntentId)
        {
                        using var dbConnection = await OpenConnectionAsync();
            
            using var dbTransaction = dbConnection.BeginTransaction();
            try
            {
                // CHANGE 1: Lookup by subscription first, fall back to customer.
                // The old "AND" version misses rows when PaymentSubscriptionId is still null
                // (trial invoices can fire before checkout.session.completed links the row).
                var resi = await _repository.GetAsync<Subscription>(dbConnection, @"SELECT TOP 1 * FROM Subscription WHERE PaymentSubscriptionId = @psid  OR (PaymentSubscriptionId IS NULL AND PaymentCustomerId = @pid)",
                    new
                    {
                        psid = subscriptionId,
                        pid = stripeCustomerId
                    }, CommandType.Text, dbTransaction);

                if (resi != null)
                {
                    // CHANGE 2: Null-safe date assignment. The old (DateTime)startDate cast
                    // throws InvalidOperationException if Stripe sends null.
                    resi.StartDate = startDate ?? resi.StartDate;
                    resi.EndDate = endDate ?? resi.EndDate;
                    resi.Status = subscriptionStatus;
                    resi.LastUpdatedDate = DateTime.UtcNow;
                    resi.TrialStartUtc = trialStartDate;
                    resi.TrialEndUtc = trialEndDate; 

                    var updRes = await _repository.UpdateAsync(dbConnection, resi, dbTransaction);
                    _logger.LogInformation($"Subscription update for SubscriptionId {subscriptionId} is now {subscriptionStatus}. Result: {updRes}");

                    //create payment object for this subscription
                    var pay = new Payment
                    {
                        Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.PaymentTable),
                        Amount = amount,
                        Provider = provider,
                        Reference = $"{invoiceId}||{paymentIntentId}",
                        SubscriptionId = resi.Id,
                        DateCreated = DateTime.UtcNow,
                        OrganizationId = resi.OrganizationId,
                        // CHANGE 3: OrganizationId is not a CIUser.Id. Use 0 = system,
                        // otherwise the FK to CIUser is invalid.
                        CreatedBy = 0
                    };

                    var payRes = await _repository.InsertAsync(dbConnection, pay, dbTransaction);

                    var org = await GetOrganizationById(Convert.ToInt32(resi.OrganizationId));

                    //update subscription status as true                    
                    org.SingleResult.IsSubscribed = true;

                    _logger.LogInformation($"Organization's ({org.SingleResult.Name}) update Result is. Result: {await _repository.UpdateAsync(dbConnection, org.SingleResult, dbTransaction)}");

                    // CHANGE 4: Audit message now reflects the actual amount paid.
                    var audit2 = ModelBuilder.BuildAuditLog("Payment Made", $"{org.SingleResult.Name} made a subscription payment of {amount:C}.", org.SingleResult.AdminEmailAddress);
                    audit2.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.AuditLogTable);
                    var audit2Res = await _repository.InsertAsync(dbConnection, audit2, dbTransaction);

                    _logger.LogInformation($"Organization's ({org.SingleResult.Name}) Subscription update for SubscriptionId {subscriptionId} is now {subscriptionStatus}. Result: {payRes}");

                    dbTransaction.Commit();

                    return org;
                }
                else
                {
                    _logger.LogInformation($"Couldn't fetch Subscription information for SubscriptionId {subscriptionId}.");
                    return await Task.FromResult(new ResponseHandler<Organization>
                    {
                        StatusCode = (int)HttpStatusCode.ExpectationFailed,
                        Message = $"Couldn't fetch Subscription information for SubscriptionId {subscriptionId}."
                    });
                }
            }
            catch (Exception ex)
            {
                dbTransaction.Rollback();
                _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscriptionFromPaymentSuceededEvent)} - {JsonConvert.SerializeObject(ex)}");
                return await Task.FromResult(new ResponseHandler<Organization>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occured"
                });
            }
            finally
            {
                dbConnection.Close();
            }
        }

        public async Task UpdateOrganizationSubscriptionFromMPEvent(CIMarketplaceSubscription subscription)
        {

                        using var dbConnection = await OpenConnectionAsync();
            
            using var dbTransaction = dbConnection.BeginTransaction();
            try
            {
                var resi = await _repository.GetAsync<Subscription>(dbConnection,
                    "SELECT * from Subscription where PaymentSubscriptionId = @psid", new
                    {
                        psid = subscription.Id,
                    }, CommandType.Text, dbTransaction);

                if (resi != null)
                {
                    resi.Status = subscription.Subscription.SaasSubscriptionStatus;
                    resi.LastUpdatedDate = DateTime.UtcNow;
                    resi.StartDate = Convert.ToDateTime(subscription.Subscription.Term.StartDate);
                    resi.EndDate = Convert.ToDateTime(subscription.Subscription.Term.EndDate);

                    var updRes = await _repository.UpdateAsync(dbConnection, resi, dbTransaction);
                    _logger.LogInformation($"Subscription update for orgId {resi.OrganizationId} is now {subscription.Subscription.SaasSubscriptionStatus}. Result: {updRes}");

                    if(subscription.Subscription.SaasSubscriptionStatus.ToLower().Equals("active"))
                    {
                        var org = await GetOrganizationById(Convert.ToInt32(resi.OrganizationId));

                        //update subscription status as true                    
                        org.SingleResult.IsSubscribed = true;

                        _logger.LogInformation($"Organization's ({org.SingleResult.Name}) update Result is. Result: {await _repository.UpdateAsync(dbConnection, org.SingleResult, dbTransaction)}");

                        var audit2 = ModelBuilder.BuildAuditLog("Payment Made", $"{org.SingleResult.Name} made a subscription payment.", org.SingleResult.AdminEmailAddress);
                        audit2.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.AuditLogTable);
                        var audit2Res = await _repository.InsertAsync(dbConnection, audit2, dbTransaction);

                        _logger.LogInformation($"Organization's ({org.SingleResult.Name}) Subscription update for SubscriptionId {resi.Id} is now {subscription.Subscription.SaasSubscriptionStatus}.");
                    }

                    dbTransaction.Commit();
                }
                else
                {
                    _logger.LogInformation($"Couldn't fetch Subscription information for orgId {resi.OrganizationId}.");
                }
            }
            catch (Exception ex)
            {
                dbTransaction.Rollback();
                _logger.LogError($"Exception at {nameof(UpdateOrganizationSubscriptionFromEvent)} - {JsonConvert.SerializeObject(ex)}");
            }
            finally
            {
                dbConnection.Close();
            }
        }

        public async Task MPDeactivateOrganizationSubscription(CIMarketplaceSubscription subscription)
        {
                        using var dbConnection = await OpenConnectionAsync();
            
            using var dbTransaction = dbConnection.BeginTransaction();
            try
            {
                var resi = await _repository.GetAsync<Subscription>(dbConnection,
                    "SELECT * from Subscription where PaymentSubscriptionId = @psid", new
                    {
                        psid = subscription.Id,
                    }, CommandType.Text, dbTransaction);

                if (resi != null)
                {
                    resi.Status = subscription.Subscription.SaasSubscriptionStatus;
                    resi.LastUpdatedDate = DateTime.UtcNow;
                    resi.StartDate = Convert.ToDateTime(subscription.Subscription.Term.StartDate);
                    resi.EndDate = Convert.ToDateTime(subscription.Subscription.Term.EndDate);

                    var updRes = await _repository.UpdateAsync(dbConnection, resi, dbTransaction);
                    _logger.LogInformation($"Subscription update for orgId {resi.OrganizationId} is now {subscription.Subscription.SaasSubscriptionStatus}. Result: {updRes}");

                    var org = await GetOrganizationById(Convert.ToInt32(resi.OrganizationId));

                    //update subscription status as false                    
                    org.SingleResult.IsSubscribed = false;

                    _logger.LogInformation($"Organization's ({org.SingleResult.Name}) update Result is. Result: {await _repository.UpdateAsync(dbConnection, org.SingleResult, dbTransaction)}");

                    var audit2 = ModelBuilder.BuildAuditLog("Payment Made", $"{org.SingleResult.Name} made a subscription payment.", org.SingleResult.AdminEmailAddress);
                    audit2.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.AuditLogTable);
                    var audit2Res = await _repository.InsertAsync(dbConnection, audit2, dbTransaction);

                    _logger.LogInformation($"Organization's ({org.SingleResult.Name}) Subscription update for SubscriptionId {resi.Id} is now {subscription.Subscription.SaasSubscriptionStatus}.");

                    dbTransaction.Commit();
                }
                else
                {
                    _logger.LogInformation($"Couldn't fetch Subscription information for orgId {resi.OrganizationId}.");
                }
            }
            catch (Exception ex)
            {
                dbTransaction.Rollback();
                _logger.LogError($"Exception at {nameof(MPDeactivateOrganizationSubscription)} - {JsonConvert.SerializeObject(ex)}");
            }
            finally
            {
                dbConnection.Close();
            }
        }


        public async Task<ResponseHandler<PendingSubscription>> CreatePendingSubscription(PendingSubscription pending)
        {
                        using var dbConnection = await OpenConnectionAsync();
            
            try
            {
                using var dbTransaction = dbConnection.BeginTransaction();

                //add pendingId to object
                pending.Id = (int)_genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.PendingSubscriptionTable).Result;

                try
                {  
                    await _repository.InsertAsync(dbConnection, pending, dbTransaction);
                    dbTransaction.Commit();
                    return new ResponseHandler<PendingSubscription> 
                    { 
                        StatusCode = 200, 
                        Message = "Created", 
                        SingleResult = new PendingSubscription
                        { 
                Id = pending.Id 
                        } 
                    };
                }
                catch(Exception ex)
                {
                    dbTransaction.Rollback();
                    _logger.LogError($"Exception at {nameof(CreatePendingSubscription)} - {JsonConvert.SerializeObject(ex)}");
                    return new ResponseHandler<PendingSubscription> { StatusCode = 500, Message = "Error" };
                } 
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(CreatePendingSubscription)} - {JsonConvert.SerializeObject(ex)}");
                return new ResponseHandler<PendingSubscription> { StatusCode = 500, Message = "Error" };
            }
            finally
            {
                dbConnection.Close();
            }
        }

        public async Task<PendingSubscription> GetPendingSubscription(long pendingId)
        {
            using var db = await OpenConnectionAsync();
            return await _repository.GetAsync<PendingSubscription>(db, "SELECT * FROM PendingSubscription WHERE Id = @id", new { id = pendingId }, CommandType.Text);
        }

        public async Task<PendingSubscription> GetPendingSubscriptionByStripeSession(string sessionId)
        {
            using var db = await OpenConnectionAsync();
            return await _repository.GetAsync<PendingSubscription>(db, "SELECT * FROM PendingSubscription WHERE StripeSessionId = @sid", new { sid = sessionId }, CommandType.Text);
        }

        public async Task UpdatePendingSubscription(PendingSubscription pending)
        {
            using var db = await OpenConnectionAsync();
            await _repository.UpdateAsync(db, pending);
        }

        public async Task MarkPendingSubscriptionLinked(long pendingId, int organizationId)
        {
            using var db = await OpenConnectionAsync();
            await _repository.ExecuteAsync(db, "UPDATE PendingSubscription SET Status='Linked', OrganizationId=@oid WHERE Id=@id", new { oid = organizationId, id = pendingId }, CommandType.Text);
        }

        public async Task<PendingSubscription?> GetPendingSubscriptionByStripeCustomer(string stripeCustomerId)
        {
            using var db = await OpenConnectionAsync();
            return await _repository.GetAsync<PendingSubscription>(db, "SELECT TOP 1 * FROM PendingSubscription WHERE ProviderCustomerId = @cid",
                new { cid = stripeCustomerId }, CommandType.Text);
        }

        public async Task<bool> MarkWebhookEventProcessedAsync(string provider, string eventId)
        {
            using var db = await OpenConnectionAsync();
            var dbTransaction = db.BeginTransaction();
            try
            {
                //add id to object
                var id = (int)_genManager.GetNextTableId(db, dbTransaction, DatabaseScripts.ProcessedWebhookEventTable).Result;

                try
                {
                    await _repository.InsertAsync(db, new ProcessedWebhookEvent
                    {
                        Id = id,
                        Provider = provider,
                        EventId = eventId,
                        ProcessedAtUtc = DateTime.UtcNow
                    }, dbTransaction);

                    dbTransaction.Commit();

                    return true;
                }
                catch (Exception ex)
                {
                    dbTransaction.Rollback();
                    _logger.LogError($"Exception at {nameof(MarkWebhookEventProcessedAsync)} - {JsonConvert.SerializeObject(ex)}");
                    return false;
                }
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return false; // duplicate
            }
            finally
            {
                db.Close();
            }
        }

        public async Task<ResponseHandler> UpsertUserIdentity(UserIdentity identity)
        {
            using var db = await OpenConnectionAsync();
            var existing = await _repository.GetAsync<UserIdentity>(db, "SELECT * FROM UserIdentity WHERE Provider=@p AND ExternalId=@e", new { p = identity.Provider, e = identity.ExternalId }, CommandType.Text);

            if (existing == null)
            {
                await _repository.InsertAsync(db, identity);
            }
            else
            {
                existing.Email = identity.Email;
                existing.TenantHint = identity.TenantHint;
                await _repository.UpdateAsync(db, existing);
            }
            return new ResponseHandler { StatusCode = 200 };
        }

        public async Task<UserIdentity> GetUserIdentity(string provider, string externalId)
        {
            using var db = await OpenConnectionAsync();
            return await _repository.GetAsync<UserIdentity>(db, "SELECT * FROM UserIdentity WHERE Provider=@p AND ExternalId=@e", new { p = provider, e = externalId }, CommandType.Text);
        }

        public async Task UpdateOrganizationSubscriptionFromMPEventSeats(string subscriptionId, int newSeats)
        {
            using var db = await OpenConnectionAsync();
            await _repository.ExecuteAsync(db, @"UPDATE Subscription SET SeatsPurchased = @s, LastUpdatedDate = GETUTCDATE() WHERE PaymentSubscriptionId = @id", new { s = newSeats, id = subscriptionId }, CommandType.Text);
        }

        public async Task<ResponseHandler<Organization>> MarkTrialEndingAsync(string subscriptionId, string stripeCustomerId, DateTime? trialEndUtc, string priceId)
        {
            try
            {
                using var dbConnection = await OpenConnectionAsync();

                var resi = await _repository.GetAsync<Subscription>(dbConnection, @"SELECT TOP 1 * FROM Subscription WHERE PaymentSubscriptionId = @sid OR (PaymentSubscriptionId IS NULL AND PaymentCustomerId = @cid)", new { sid = subscriptionId, cid = stripeCustomerId }, CommandType.Text);

                if (resi == null)
                {
                    _logger.LogInformation($"TrialWillEnd: no Subscription row yet for {subscriptionId}.");
                    return new ResponseHandler<Organization>
                    {
                        StatusCode = (int)HttpStatusCode.ExpectationFailed,
                        Message = "Subscription not yet linked."
                    };
                }

                // Persist the authoritative trial end in case it drifted
                resi.TrialEndUtc = trialEndUtc ?? resi.TrialEndUtc;
                resi.LastUpdatedDate = DateTime.UtcNow;

                await _repository.UpdateAsync(dbConnection, resi);

                var audit = ModelBuilder.BuildAuditLog("Trial Ending Soon", $"Trial for subscription {subscriptionId} ends on {resi.TrialEndUtc:u}.", "CITracker");
                audit.Id = await _genManager.GetNextTableId(dbConnection, null, DatabaseScripts.AuditLogTable);
                await _repository.InsertAsync(dbConnection, audit);

                var org = await GetOrganizationById(Convert.ToInt32(resi.OrganizationId));

                _logger.LogInformation($"TrialWillEnd recorded for {subscriptionId}; ends {resi.TrialEndUtc:u}.");

                return org;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception at {nameof(MarkTrialEndingAsync)} - {JsonConvert.SerializeObject(ex)}");
                return new ResponseHandler<Organization>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occurred"
                };
            }
        }

        public async Task<ResponseHandler<Organization>> MarkPaymentFailedAsync(string subscriptionId, string stripeCustomerId, string invoiceId, decimal amountDue, int attemptCount, DateTime? nextAttemptUtc, string hostedInvoiceUrl)
        {
                        using var dbConnection = await OpenConnectionAsync();
            
            using var dbTransaction = dbConnection.BeginTransaction();

            try
            {
                var resi = await _repository.GetAsync<Subscription>(dbConnection, @"SELECT TOP 1 * FROM Subscription WHERE PaymentSubscriptionId = @sid OR (PaymentSubscriptionId IS NULL AND PaymentCustomerId = @cid)", new { sid = subscriptionId, cid = stripeCustomerId }, CommandType.Text, dbTransaction);

                if (resi == null)
                {
                    _logger.LogInformation($"PaymentFailed: no Subscription row yet for {subscriptionId}.");
                    dbTransaction.Rollback();
                    return new ResponseHandler<Organization>
                    {
                        StatusCode = (int)HttpStatusCode.ExpectationFailed,
                        Message = "Subscription not yet linked."
                    };
                }

                // Don't downgrade a trialing subscription; only flag past_due once the paid
                // period has actually started.
                if (resi.Status == SubscriptionStatus.TRIALING.ToString())
                {
                    _logger.LogInformation(
                        $"PaymentFailed for {subscriptionId} but subscription is still TRIALING; " +
                        $"leaving status unchanged.");
                }
                else
                {
                    resi.Status = SubscriptionStatus.PAST_DUE.ToString();
                }

                resi.LastUpdatedDate = DateTime.UtcNow;
                await _repository.UpdateAsync(dbConnection, resi, dbTransaction);

                // Record the failed attempt as a zero-amount Payment for the audit trail
                var pay = new Payment
                {
                    Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.PaymentTable),
                    Amount = 0m,                    // no money moved
                    Provider = "Stripe",
                    Reference = $"{invoiceId}||FAILED",
                    SubscriptionId = resi.Id,
                    DateCreated = DateTime.UtcNow,
                    OrganizationId = resi.OrganizationId,
                    CreatedBy = 0
                };
                await _repository.InsertAsync(dbConnection, pay, dbTransaction);

                var org = await GetOrganizationById(Convert.ToInt32(resi.OrganizationId));

                var audit = ModelBuilder.BuildAuditLog("Payment Failed", $"{org.SingleResult.Name} payment of {amountDue:C} failed (attempt {attemptCount}, next {nextAttemptUtc:u}).", org.SingleResult.AdminEmailAddress);
                audit.Id = await _genManager.GetNextTableId(dbConnection, dbTransaction, DatabaseScripts.AuditLogTable);
                await _repository.InsertAsync(dbConnection, audit, dbTransaction);

                dbTransaction.Commit();

                _logger.LogInformation($"PaymentFailed recorded for {subscriptionId}; amount due {amountDue:C}, attempt {attemptCount}, next attempt {nextAttemptUtc:u}.");

                return org;
            }
            catch (Exception ex)
            {
                dbTransaction.Rollback();
                _logger.LogError($"Exception at {nameof(MarkPaymentFailedAsync)} - {JsonConvert.SerializeObject(ex)}");
                return new ResponseHandler<Organization>
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Message = "An error occurred"
                };
            }
            finally
            {
                dbConnection.Close();
            }
        }
    }
}
