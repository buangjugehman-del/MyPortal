DECLARE @Email NVARCHAR(256) = 'admin@gmail.com';

DECLARE @UserId NVARCHAR(450);
DECLARE @RoleId NVARCHAR(450);

-- Find the registered account
SELECT @UserId = Id
FROM AspNetUsers
WHERE Email = @Email;

-- Check whether the account exists
IF @UserId IS NULL
BEGIN
    SELECT 'User account not found. Check your email.' AS Result;
    RETURN;
END;

-- Find the Admin role
SELECT @RoleId = Id
FROM AspNetRoles
WHERE Name = 'Admin';

-- Check whether the Admin role exists
IF @RoleId IS NULL
BEGIN
    SELECT 'Admin role not found. Check role seeding.' AS Result;
    RETURN;
END;

-- Assign Admin role if not already assigned
IF NOT EXISTS (
    SELECT 1
    FROM AspNetUserRoles
    WHERE UserId = @UserId
    AND RoleId = @RoleId
)
BEGIN
    INSERT INTO AspNetUserRoles (UserId, RoleId)
    VALUES (@UserId, @RoleId);
END;

SELECT 'Admin role assigned successfully!' AS Result;