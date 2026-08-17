using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 5. CLIENTS CONTROLLER - Client Management
    // ========================================================================
    [Authorize]
    public class ClientsController : Controller
    {
        private readonly IClientService _clientService;

        public ClientsController(IClientService clientService)
        {
            _clientService = clientService;
        }

        // GET: /Clients
        public async Task<IActionResult> Index(string searchTerm)
        {
            IEnumerable<Client> clients;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                clients = await _clientService.SearchClientsAsync(searchTerm);
                ViewBag.SearchTerm = searchTerm;
            }
            else
            {
                clients = await _clientService.GetAllClientsAsync();
            }

            return View(clients);
        }

        // GET: /Clients/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);
            if (client == null)
            {
                return NotFound();
            }

            var purchaseHistory = await _clientService.GetClientPurchaseHistoryAsync(id);
            var totalSpending = await _clientService.GetClientTotalSpendingAsync(id);
            var referralCount = await _clientService.GetReferralCountAsync(id);

            ViewBag.PurchaseHistory = purchaseHistory;
            ViewBag.TotalSpending = totalSpending;
            ViewBag.ReferralCount = referralCount;

            return View(client);
        }

        // GET: /Clients/Create
        public async Task<IActionResult> Create()
        {
            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            return View();
        }

        // POST: /Clients/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Client client)
        {
            ModelState.Remove("Sales");
            ModelState.Remove("Referrals");
            ModelState.Remove("ReferredBy");
            if (ModelState.IsValid)
            {
                var result = await _clientService.CreateClientAsync(client);
                if (result)
                {
                    TempData["Success"] = "Client created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to create client.");
            }

            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            return View(client);
        }

        // GET: /Clients/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);
            if (client == null)
            {
                return NotFound();
            }

            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            return View(client);
        }

        // POST: /Clients/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Client client)
        {
            if (id != client.Id)
            {
                return NotFound();
            }

            ModelState.Remove("Sales");
            ModelState.Remove("Referrals");
            ModelState.Remove("ReferredBy");
            if (ModelState.IsValid)
            {
                var result = await _clientService.UpdateClientAsync(client);
                if (result)
                {
                    TempData["Success"] = "Client updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to update client.");
            }

            var clients = await _clientService.GetAllClientsAsync();
            ViewBag.Clients = clients;
            return View(client);
        }

        // POST: /Clients/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _clientService.DeleteClientAsync(id);
            if (result)
            {
                TempData["Success"] = "Client deleted successfully!";
            }
            else
            {
                TempData["Error"] = "Failed to delete client.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Clients/Referrals/5
        public async Task<IActionResult> Referrals(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);
            if (client == null)
            {
                return NotFound();
            }

            var referrals = await _clientService.GetClientReferralsAsync(id);
            ViewBag.Client = client;
            return View(referrals);
        }
    }

}
