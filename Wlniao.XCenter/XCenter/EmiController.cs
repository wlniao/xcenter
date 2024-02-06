using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Wlniao;
using Wlniao.XServer;
using static System.Collections.Specialized.BitVector32;

namespace Wlniao.XCenter
{
    /// <summary>
    /// Emi应用基础Controller
    /// </summary>
    public partial class EmiController : XCoreController
    {
        /// <summary>
        /// EMI主程序接口访问工具
        /// </summary>
        private EmiContext ctx = null;
        /// <summary>
        /// 主平台登录会话状态
        /// </summary>
        private XSession xsession = null;
        /// <summary>
        /// 会话加密密钥
        /// </summary>
        private String sm4key = null;
        /// <summary>
        /// 
        /// </summary>
        /// <param name="context"></param>
        public override void OnActionExecuted(ActionExecutedContext context)
        {
            if (ctx != null && string.IsNullOrEmpty(ViewBag.eHost))
            {
                ViewBag.eHost = ctx?.EmiHost;
            }
            base.OnActionExecuted(context);
        }

        /// <summary>
        /// 构造认证令牌
        /// </summary>
        /// <returns></returns>
        [NonAction]
        public IActionResult BuildTicket()
        {
            return CheckSession((xsession, ctx) =>
            {
                return Json(new { success = true, ctx.domain, ticket = xsession.BuildTicket() });
            });
        }
        /// <summary>
        /// 请求内容反序列化
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        [NonAction]
        public T InputDeserialize<T>(String sm4key = null)
        {
            this.sm4key = sm4key;
            var input = GetPostString();
            if (string.IsNullOrEmpty(input))
            {
                return default(T);
            }
            else if (string.IsNullOrEmpty(this.sm4key))
            {
                var sm2token = HeaderRequest("sm2token");
                if (!string.IsNullOrEmpty(input) && !string.IsNullOrEmpty(sm2token) && Context.XCenterPublicKey != null)
                {
                    this.sm4key = Wlniao.Encryptor.SM2DecryptByPrivateKey(Crypto.Helper.Decode(sm2token), Context.XCenterPublicKey);
                }
            }
            if (!string.IsNullOrEmpty(this.sm4key))
            {
                input = Wlniao.Encryptor.SM4DecryptECBFromHex(input, this.sm4key, true);
                if (string.IsNullOrEmpty(input))
                {
                    return default(T);
                    throw new Exception("请求内容解密失败");
                }
            }
            return JsonSerializer.Deserialize<T>(input, new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            });
        }

        /// <summary>
        /// 输出内容序列化
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        [NonAction]
        public String OutputSerialize<T>(ApiResult<T> result)
        {
            var output = "";
            var option = new JsonSerializerOptions { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };
            if (string.IsNullOrEmpty(this.sm4key))
            {
                output = JsonSerializer.Serialize<ApiResult<T>>(result, option);
            }
            else
            {
                var tmp = new ApiResult<String>
                {
                    code = result.code,
                    node = result.node,
                    tips = result.tips,
                    traceid = result.traceid,
                    message = result.message,
                    success = result.success,
                };
                if (result.data is string)
                {
                    tmp.data = Encryptor.SM4EncryptECBToHex(result.data.ToString(), this.sm4key, true);
                }
                else
                {
                    var json = JsonSerializer.Serialize<T>(result.data, option);
                    tmp.data = Encryptor.SM4EncryptECBToHex(json, this.sm4key, true);
                }
                output = JsonSerializer.Serialize<ApiResult<String>>(tmp, option);
            }
            return output;
        }
        /// <summary>
        /// 检查系统使用授权
        /// </summary>
        /// <param name="func"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        [NonAction]
        public IActionResult CheckAuth(Func<EmiContext, IActionResult> func, IActionResult result = null)
        {
            var msg = "";
            var ehost = GetCookies("ehost");
            if (Request.Query.Keys.Contains("ehost"))
            {
                ehost = GetRequestNoSecurity("ehost");
                Response.Cookies.Append("ehost", ehost, IsHttps ? new CookieOptions { Secure = true, SameSite = SameSiteMode.None } : new CookieOptions { });
            }
            else if (string.IsNullOrEmpty(ehost))
            {
                ehost = HeaderRequest("x-domain", EmiContext.XCenterDomain);
            }
            if (!string.IsNullOrEmpty(ehost))
            {
                ctx = EmiContext.Load(ehost);
                if (ctx.install)
                {
                    return func.Invoke(ctx);
                }
                else
                {
                    msg = ctx.message;
                }
            }
            else
            {
                msg = "访问无效，请求超时或已失效";
            }
            if (result == null)
            {
                if (Request.Method == "POST" || (Request.Query != null && Request.Query.ContainsKey("do")))
                {
                    Response.Headers.TryAdd("Access-Control-Expose-Headers", new Microsoft.Extensions.Primitives.StringValues("*"));
                    Response.Headers.TryAdd("Authify-State", new Microsoft.Extensions.Primitives.StringValues("false"));
                    result = Json(new { success = false, message = msg });
                }
                else
                {
                    result = ErrorMsg(msg);
                }
            }
            return result;
        }
        /// <summary>
        /// 检查登录认证状态
        /// </summary>
        /// <param name="func"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        [NonAction]
        public IActionResult CheckSession(Func<XSession, EmiContext, IActionResult> func, IActionResult result = null)
        {
            return CheckAuth((ctx) =>
            {
                var msg = "";
                var authorization = HeaderRequest("Authorization");
                if (Request.Query.Keys.Contains("xsession"))
                {
                    authorization = GetRequestNoSecurity("xsession");
                    Response.Cookies.Append("xs_" + ctx.app, authorization, IsHttps ? new CookieOptions { Secure = true, SameSite = SameSiteMode.None } : new CookieOptions { });
                }
                else if (string.IsNullOrEmpty(authorization))
                {
                    authorization = GetCookies("xs_" + ctx.app);
                }
                xsession = new XSession(ctx, authorization);
                if (xsession.IsValid && xsession.OwnerId == ctx.owner)
                {
                    return func.Invoke(xsession, ctx);
                }
                else
                {
                    if (result == null)
                    {
                        msg = "暂未登录或已失效，请登录";
                        if (Request.Method == "POST" || (Request.Query != null && Request.Query.ContainsKey("do")))
                        {
                            Response.Headers.TryAdd("Access-Control-Expose-Headers", new Microsoft.Extensions.Primitives.StringValues("*"));
                            Response.Headers.TryAdd("Authify-State", new Microsoft.Extensions.Primitives.StringValues("false"));
                            result = Json(new { success = false, message = msg });
                        }
                        else
                        {
                            result = ErrorMsg(msg);
                        }
                    }
                    return result;
                }
            }, result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="Code"></param>
        /// <param name="func"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        [NonAction]
        public IActionResult? CheckPermission(String Code, Func<IActionResult> func, IActionResult result = null)
        {
            if (ctx == null || xsession == null)
            {
                return Json(new { success = false, message = "请先调用“CheckSession”后再进行权限验证" });
            }
            else if (string.IsNullOrEmpty(Code))
            {
                if (Request.Method == "POST" || !string.IsNullOrEmpty(method))
                {
                    errorMsg = "";
                    return Json(new { success = false, message = "要验证的权限无效，请检查权限编码是否正确" });
                }
                else
                {
                    errorMsg = "要验证的权限无效，请检查权限编码是否正确";
                    errorTitle = "操作未授权";
                    var errorPage = new ContentResult();
                    errorPage.ContentType = "text/html;charset=utf-8";
                    errorPage.Content = errorHtml.Replace("{{errorMsg}}", errorMsg).Replace("{{errorTitle}}", errorTitle).Replace("{{errorIcon}}", errorIcon);
                    return errorPage;
                }
            }
            else
            {
                var rlt = ctx.EmiGet<Boolean>("app", "permission"
                    , new KeyValuePair<string, string>("sid", xsession.UserSid)
                    , new KeyValuePair<string, string>("code", Code));
                if (rlt.data)
                {
                    return func?.Invoke();
                }
                else if (Request.Method == "POST" || string.IsNullOrEmpty(method))
                {
                    errorMsg = rlt.message;
                    errorTitle = "操作未授权";
                    var errorPage = new ContentResult();
                    errorPage.ContentType = "text/html;charset=utf-8";
                    errorPage.Content = errorHtml.Replace("{{errorMsg}}", errorMsg).Replace("{{errorTitle}}", errorTitle).Replace("{{errorIcon}}", errorIcon);
                    return errorPage;
                }
                else
                {
                    errorMsg = "";
                    return Json(new { success = false, message = rlt.message });
                }
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="Code"></param>
        /// <param name="Organ"></param>
        /// <param name="func"></param>
        /// <returns></returns>
        [NonAction]
        public IActionResult? CheckPermission(String Code, String Organ, Func<IActionResult> func)
        {
            if (ctx == null || xsession == null)
            {
                return Json(new { success = false, message = "请先调用“CheckSession”后再进行权限验证" });
            }
            else if (string.IsNullOrEmpty(Code))
            {
                if (Request.Method == "POST" || !string.IsNullOrEmpty(method))
                {
                    errorMsg = "";
                    return Json(new { success = false, message = "要验证的权限无效，请检查权限编码是否正确" });
                }
                else
                {
                    errorMsg = "要验证的权限无效，请检查权限编码是否正确";
                    errorTitle = "操作未授权";
                    var errorPage = new ContentResult();
                    errorPage.ContentType = "text/html;charset=utf-8";
                    errorPage.Content = errorHtml.Replace("{{errorMsg}}", errorMsg).Replace("{{errorTitle}}", errorTitle).Replace("{{errorIcon}}", errorIcon);
                    return errorPage;
                }
            }
            else
            {
                var rlt = ctx.EmiGet<Boolean>("app", "permissionorgan"
                    , new KeyValuePair<string, string>("sid", xsession.UserSid)
                    , new KeyValuePair<string, string>("code", Code)
                    , new KeyValuePair<string, string>("organ", Organ));
                if (rlt.data)
                {
                    return func?.Invoke();
                }
                else if (Request.Method == "POST" || string.IsNullOrEmpty(method))
                {
                    errorMsg = rlt.message;
                    errorTitle = "操作未授权";
                    var errorPage = new ContentResult();
                    errorPage.ContentType = "text/html;charset=utf-8";
                    errorPage.Content = errorHtml.Replace("{{errorMsg}}", errorMsg).Replace("{{errorTitle}}", errorTitle).Replace("{{errorIcon}}", errorIcon);
                    return errorPage;
                }
                else
                {
                    errorMsg = "";
                    return Json(new { success = false, message = rlt.message });
                }
            }
        }

        /// <summary>
        /// 返回无权限提示
        /// </summary>
        /// <param name="ajax"></param>
        /// <returns></returns>
        [NonAction]
        public IActionResult NoPermission(Boolean ajax = false)
        {
            if (ajax || Request.Method == "POST" || !string.IsNullOrEmpty(method))
            {
                errorMsg = "";
                return Json(new { success = false, message = "您暂无执行当前操作的权限" });
            }
            else
            {
                errorMsg = "您暂无执行当前操作的权限";
                errorTitle = "操作未授权";
                var errorPage = new ContentResult();
                errorPage.ContentType = "text/html;charset=utf-8";
                errorPage.Content = errorHtml.Replace("{{errorMsg}}", errorMsg).Replace("{{errorTitle}}", errorTitle).Replace("{{errorIcon}}", errorIcon);
                return errorPage;
            }
        }


    }
}