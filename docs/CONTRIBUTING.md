# Contributing to WorkHub

Thank you for your interest in contributing to **WorkHub**! This document provides guidelines and instructions for contributing to the project.

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## ?? Table of Contents

1. [Code of Conduct](#code-of-conduct)
2. [Getting Started](#getting-started)
3. [How to Contribute](#how-to-contribute)
4. [Development Workflow](#development-workflow)
5. [Coding Standards](#coding-standards)
6. [Pull Request Process](#pull-request-process)
7. [Reporting Issues](#reporting-issues)

---

## ?? Code of Conduct

### Our Pledge

We are committed to providing a welcoming and inclusive environment for all contributors.

### Expected Behavior

- ? Be respectful and inclusive
- ? Accept constructive criticism
- ? Focus on what's best for the community
- ? Show empathy towards others

### Unacceptable Behavior

- ? Harassment or discriminatory language
- ? Personal attacks or trolling
- ? Publishing others' private information
- ? Unprofessional conduct

---

## ?? Getting Started

### Prerequisites

Before contributing, ensure you have:

- **.NET 10 SDK** or later
- **SQL Server** (LocalDB or full version)
- **Git** for version control
- **Visual Studio 2022** or **VS Code** with C# extension

### Setup Your Development Environment

1. **Fork the Repository**
   ```bash
   # Click "Fork" on GitHub
   # Clone your fork
   git clone https://github.com/YOUR_USERNAME/WorkHub.git
   cd WorkHub/WorkHub.BE
   ```

2. **Add Upstream Remote**
   ```bash
   git remote add upstream https://github.com/pnnanh/WorkHub.git
   ```

3. **Setup the Project**
   ```bash
   # Restore packages
   dotnet restore
   
   # Apply migrations
   dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
   
   # Run the application
   dotnet run --project src/WebApi
   ```

4. **Verify Setup**
   - Open `https://localhost:7117/swagger`
   - You should see the API documentation

---

## ??? How to Contribute

### Types of Contributions

We welcome the following types of contributions:

1. **Bug Fixes** - Fix identified issues
2. **New Features** - Add new functionality
3. **Documentation** - Improve or add documentation
4. **Tests** - Add or improve test coverage
5. **Performance** - Optimize existing code
6. **Refactoring** - Improve code quality

### Finding Issues to Work On

- Check the [Issues](https://github.com/pnnanh/WorkHub/issues) page
- Look for labels:
  - `good first issue` - Great for newcomers
  - `help wanted` - We need help on these
  - `bug` - Bug fixes needed
  - `enhancement` - New features

### Claiming an Issue

Before starting work:
1. Comment on the issue saying you'd like to work on it
2. Wait for maintainer approval
3. Start working only after getting assigned

---

## ?? Development Workflow

### 1. Create a Feature Branch

```bash
# Update your fork
git checkout dev
git pull upstream dev

# Create a feature branch
git checkout -b feature/your-feature-name
# or
git checkout -b fix/bug-description
```

### 2. Make Your Changes

Follow our [Development Guidelines](./docs/guides/DEVELOPMENT.md):

- ? Write clean, readable code
- ? Follow naming conventions
- ? Add XML documentation comments
- ? Include unit tests
- ? Update relevant documentation

### 3. Commit Your Changes

Use [Conventional Commits](https://www.conventionalcommits.org/):

```bash
# Feature
git commit -m "feat(tasks): add mark as important functionality"

# Bug fix
git commit -m "fix(auth): resolve token expiration issue"

# Documentation
git commit -m "docs: update API reference for tasks module"

# Tests
git commit -m "test(tasks): add tests for mark as important"

# Refactor
git commit -m "refactor(teams): simplify member validation logic"
```

**Commit Types:**
- `feat:` - New feature
- `fix:` - Bug fix
- `docs:` - Documentation changes
- `test:` - Adding or updating tests
- `refactor:` - Code refactoring
- `perf:` - Performance improvements
- `chore:` - Maintenance tasks

### 4. Push Your Changes

```bash
git push origin feature/your-feature-name
```

### 5. Create a Pull Request

1. Go to your fork on GitHub
2. Click "New Pull Request"
3. Select `dev` as the base branch
4. Fill out the PR template
5. Submit the PR

---

## ?? Coding Standards

### General Guidelines

1. **Follow Clean Architecture**
   - Domain logic in Domain layer
   - Business logic in Application layer
   - Infrastructure in Infrastructure layer

2. **Use CQRS Pattern**
   - Separate Commands (write) and Queries (read)
   - Use MediatR for all operations

3. **Result Pattern for Errors**
   ```csharp
   // ? GOOD
   return Result.Success(data);
   return Result.Failure(Error.NotFound("...", "..."));
   
   // ? BAD
   throw new NotFoundException("..."); // For expected errors
   ```

4. **Async/Await**
   ```csharp
   // ? GOOD
   public async Task<Result> HandleAsync(Command request, CancellationToken ct)
   {
       await _repository.AddAsync(entity, ct);
       await _unitOfWork.SaveChangesAsync(ct);
   }
   
   // ? BAD
   public Result Handle(Command request)
   {
       _repository.AddAsync(entity).Wait(); // Blocks thread!
   }
   ```

5. **Naming Conventions**
   - Classes: `PascalCase`
   - Methods: `PascalCase`
   - Parameters: `camelCase`
   - Private fields: `_camelCase`
   - Constants: `PascalCase`

### Code Style

- Use **4 spaces** for indentation (not tabs)
- **Line length**: Max 120 characters
- **File encoding**: UTF-8
- **Line endings**: LF (Unix-style)

For complete guidelines, see [Development Guidelines](./docs/guides/DEVELOPMENT.md).

---

## ?? Pull Request Process

### Before Submitting

Ensure your PR meets these requirements:

- [ ] Code compiles without errors
- [ ] All tests pass (`dotnet test`)
- [ ] New features have unit tests
- [ ] Documentation is updated
- [ ] No merge conflicts with `dev` branch
- [ ] Follows coding standards
- [ ] Commit messages follow convention

### PR Template

When creating a PR, include:

```markdown
## Description
Brief description of what this PR does

## Type of Change
- [ ] Bug fix
- [ ] New feature
- [ ] Breaking change
- [ ] Documentation update

## Related Issues
Closes #123

## How to Test
1. Step 1
2. Step 2
3. Expected result

## Checklist
- [ ] Code compiles
- [ ] Tests pass
- [ ] Documentation updated
- [ ] No breaking changes (or documented if yes)
```

### Review Process

1. **Automated Checks**
   - Build must succeed
   - All tests must pass
   - Code coverage should not decrease

2. **Code Review**
   - At least 1 maintainer approval required
   - Address all review comments
   - Make requested changes

3. **Merge**
   - Squash and merge to `dev`
   - Delete feature branch after merge

---

## ?? Reporting Issues

### Bug Reports

When reporting a bug, include:

1. **Title**: Clear, descriptive summary
2. **Description**: What happened vs. what you expected
3. **Steps to Reproduce**:
   ```
   1. Go to '...'
   2. Click on '...'
   3. See error
   ```
4. **Environment**:
   - OS: Windows 11
   - .NET Version: .NET 10.0
   - Database: SQL Server 2022
5. **Screenshots/Logs**: If applicable
6. **Possible Solution**: If you have ideas

### Feature Requests

For new features:

1. **Use Case**: Describe the problem
2. **Proposed Solution**: How should it work?
3. **Alternatives**: Other approaches considered
4. **Additional Context**: Mockups, examples, etc.

### Security Vulnerabilities

**DO NOT** create public issues for security vulnerabilities!

See [SECURITY.md](./SECURITY.md) for responsible disclosure.

---

## ?? Additional Resources

### Documentation

- [Quick Start Guide](./docs/QUICK_START.md)
- [Developer Guide](./docs/DEVELOPER_GUIDE.md)
- [Architecture Overview](./docs/architecture/OVERVIEW.md)
- [API Reference](./docs/API_REFERENCE.md)

### Communication

- **GitHub Issues**: Bug reports and feature requests
- **GitHub Discussions**: General questions and ideas
- **Pull Requests**: Code contributions

---

## ?? Learning Resources

New to Clean Architecture or DDD?

- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Domain-Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html)
- [CQRS Pattern](https://martinfowler.com/bliki/CQRS.html)
- [Vertical Slice Architecture](https://jimmybogard.com/vertical-slice-architecture/)

---

## ? Recognition

Contributors will be:
- Listed in our [Contributors](https://github.com/pnnanh/WorkHub/graphs/contributors) page
- Mentioned in release notes for significant contributions
- Eligible for "Contributor" badge

---

## ?? License

By contributing to WorkHub, you agree that your contributions will be licensed under the project's license (see [LICENSE](./LICENSE) file).

---

## ?? Thank You!

Every contribution, no matter how small, helps make WorkHub better. We appreciate your time and effort!

**Questions?** Feel free to ask in [GitHub Discussions](https://github.com/pnnanh/WorkHub/discussions).

---

*Last Updated: February 2026 | Version 3.2.0*
