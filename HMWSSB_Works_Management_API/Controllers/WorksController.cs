using System.Text.Json;
using HMWSSB_Works_Management_API.Helpers;
using HMWSSB_Works_Management_API.Models;
using HMWSSB_Works_Management_API.Services;
using Microsoft.AspNetCore.Mvc;

namespace HMWSSB_Works_Management_API.Controllers
{
    /// <summary>
    /// Works data for the web app.
    ///   GET  api/works/load        everything after login
    ///   POST api/works/sync        save the user's changes (one transaction)
    ///   GET  api/works/proposals   short list of works (search / reports)
    ///   GET  api/works/proposal?id=WM/2026-27/0001          one work
    ///   GET  api/works/proposal/history?id=WM/2026-27/0001  its audit trail
    ///   POST api/works/reset       Admin only: back to the sample data
    /// </summary>
    [ApiController]
    [Route("api/works")]
    public class WorksController : ModuleController
    {
        private readonly WorksService _svc;

        public WorksController(WorksService svc)
        {
            _svc = svc;
        }

        private int Uid => User.GetUserId() ?? throw new ApiException(401, "Sign in again");
        private string RoleKey => User.GetRoleKey();

        [HttpGet("load")]
        public async Task<IActionResult> Load()
        {
            try
            {
                var data = await _svc.Load(Uid, Actor, RoleKey);
                return Ok2("OK", data);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpPost("sync")]
        public async Task<IActionResult> Sync([FromBody] JsonElement changes)
        {
            try
            {
                if (changes.ValueKind != JsonValueKind.Object)
                    return Fail(400, "The changes must be a JSON object.");

                var data = await _svc.Sync(Uid, Actor, RoleKey, changes);
                return Ok2("Saved", data);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpGet("proposals")]
        public async Task<IActionResult> Proposals([FromQuery] ProposalListQuery q)
        {
            try
            {
                var data = await _svc.ProposalList(q, Uid, Actor, RoleKey);
                return Ok2("OK", data);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpGet("proposal")]
        public async Task<IActionResult> Proposal([FromQuery] string id)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(id))
                    return Fail(400, "Proposal id is required.");

                var data = await _svc.ProposalGet(id.Trim(), Uid, Actor, RoleKey);
                return Ok2("OK", data);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpGet("proposal/history")]
        public async Task<IActionResult> ProposalHistory([FromQuery] string id)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(id))
                    return Fail(400, "Proposal id is required.");

                var data = await _svc.ProposalHistory(id.Trim(), Uid, Actor, RoleKey);
                return Ok2("OK", data);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpPost("reset")]
        [RequireMenu("admin")]
        public async Task<IActionResult> Reset([FromBody] JsonElement sample)
        {
            try
            {
                if (sample.ValueKind != JsonValueKind.Object)
                    return Fail(400, "The sample data must be a JSON object.");

                var data = await _svc.Reset(Uid, Actor, RoleKey, sample);
                return Ok2("Data reset to the sample data", data);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }
    }
}