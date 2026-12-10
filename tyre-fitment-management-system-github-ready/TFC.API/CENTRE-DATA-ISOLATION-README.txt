TFC.API - TWO-CENTRE DATA ISOLATION FIX
======================================

Changes included
----------------
1. CentreScope no longer treats an Admin with a missing TFC_ID as a system-wide admin.
   Admins, managers and staff can only read/update records linked to their assigned TFC_ID.
   If their account has no centre assignment, centre-scoped queries return no records.
2. Staff-created customers are rejected if the staff account has no centre assignment,
   preventing customers from being created without the intended centre link.
3. Customers can still see services from BOTH centres in GET /api/Customers/services
   and choose either centre when creating a request. The request's TFC_Service_ID
   determines which centre receives the request.
4. Existing scope checks remain in place for requests, stock, staff, centre lists,
   payment-proof listing/download/review, and technician assignment.

IMPORTANT DATABASE CHECK
------------------------
The app uses the centre assignment stored in ITAdmins.TFC_ID, Managers.TFC_ID,
and Technicians.TFC_ID. Run this query against the same SQL Server database used by
TFC.API to confirm each admin/manager/staff account has the right centre assignment:

SELECT 'Admin' AS RoleName, p.Person_ID, p.Username, c.TFC_ID, c.Name AS CentreName
FROM dbo.ITAdmins a JOIN dbo.Persons p ON p.Person_ID = a.Person_ID
LEFT JOIN dbo.Tyre_Fitment_Centres c ON c.TFC_ID = a.TFC_ID
UNION ALL
SELECT 'Manager', p.Person_ID, p.Username, c.TFC_ID, c.Name
FROM dbo.Managers m JOIN dbo.Persons p ON p.Person_ID = m.Person_ID
LEFT JOIN dbo.Tyre_Fitment_Centres c ON c.TFC_ID = m.TFC_ID
UNION ALL
SELECT 'Staff', p.Person_ID, p.Username, c.TFC_ID, c.Name
FROM dbo.Technicians t JOIN dbo.Persons p ON p.Person_ID = t.Person_ID
LEFT JOIN dbo.Tyre_Fitment_Centres c ON c.TFC_ID = t.TFC_ID
ORDER BY RoleName, p.Username;

The centre IDs in the supplied SQL seed are 11 (Isaiah Isaacs Tyres) and 12
(Ludovic Ngassa Tyre Shop). Confirm these names/IDs in your actual database before
changing any assignments. Do not assign a user to a centre based only on username.

MANUAL TESTS
------------
1. Log in as an admin/manager/staff account assigned to centre 11. GET
   /api/Admin/requests or /api/Manager/requests (depending on role) must only show
   requests whose TFC_Service_ID points to a service at centre 11.
2. Repeat for a user assigned to centre 12; no centre-11 requests should appear.
3. Try PUT status or manager assignment with a request ID from the other centre.
   It should return 404 and leave the request unchanged.
4. GET /api/Payments as a manager/admin should only show payment proofs for that
   user's centre. Downloading/reviewing a proof from the other centre should return
   404.
5. Log in as a customer. GET /api/Customers/services should list services from both
   centres. Submit a request for each centre and verify each appears only in the
   corresponding centre's staff dashboard.
6. Verify the centre assignments using the SQL query above. Unassigned staff/admin
   accounts now see no centre data and cannot create centre-linked customers.

BUILD NOTE
----------
This environment did not have the .NET SDK installed, so the project could not be
compiled here. Open TFC.API.sln in Visual Studio 2022, restore NuGet packages, then
Build > Build Solution and run the manual tests above before publishing.
