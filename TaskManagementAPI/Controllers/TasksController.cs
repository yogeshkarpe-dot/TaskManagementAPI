using Microsoft.AspNetCore.Mvc;
using TaskManagementAPI.Models;
using TaskManagementAPI.Models.DTOs;
using TaskManagementAPI.Services;

namespace TaskManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ILogger<TasksController> _logger;

    public TasksController(ITaskService taskService, ILogger<TasksController> logger)
    {
        _taskService = taskService;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<TaskItem>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResponse<TaskItem>>>> GetTasks(
        [FromQuery] TaskQueryParameters parameters)
    {
        try
        {
            var result = await _taskService.GetTasksAsync(parameters);
            return Ok(ApiResponse<PagedResponse<TaskItem>>.SuccessResponse(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving tasks");
            return StatusCode(500, ApiResponse<PagedResponse<TaskItem>>.ErrorResponse(
                "An error occurred while retrieving tasks"));
        }
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<TaskItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TaskItem>>> GetTask(
        string id,
        [FromQuery] string category)
    {
        if (string.IsNullOrEmpty(category))
        {
            return BadRequest(ApiResponse<TaskItem>.ErrorResponse(
                "Category is required as a query parameter"));
        }

        try
        {
            var task = await _taskService.GetTaskByIdAsync(id, category);

            if (task == null)
            {
                return NotFound(ApiResponse<TaskItem>.ErrorResponse(
                    $"Task with ID {id} not found"));
            }

            return Ok(ApiResponse<TaskItem>.SuccessResponse(task));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving task {TaskId}", id);
            return StatusCode(500, ApiResponse<TaskItem>.ErrorResponse(
                "An error occurred while retrieving the task"));
        }
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TaskItem>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<TaskItem>>> CreateTask(
        [FromBody] CreateTaskRequest request)
    {
        try
        {
            var task = await _taskService.CreateTaskAsync(request);

            return CreatedAtAction(
                nameof(GetTask),
                new { id = task.Id, category = task.Category },
                ApiResponse<TaskItem>.SuccessResponse(task, "Task created successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating task");
            return StatusCode(500, ApiResponse<TaskItem>.ErrorResponse(
                "An error occurred while creating the task"));
        }
    }

    [HttpPatch("{id}")]
    [ProducesResponseType(typeof(ApiResponse<TaskItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TaskItem>>> UpdateTask(
        string id,
        [FromQuery] string category,
        [FromBody] UpdateTaskRequest request)
    {
        if (string.IsNullOrEmpty(category))
        {
            return BadRequest(ApiResponse<TaskItem>.ErrorResponse(
                "Category is required as a query parameter"));
        }

        try
        {
            var task = await _taskService.UpdateTaskAsync(id, category, request);
            return Ok(ApiResponse<TaskItem>.SuccessResponse(task, "Task updated successfully"));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<TaskItem>.ErrorResponse(
                $"Task with ID {id} not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating task {TaskId}", id);
            return StatusCode(500, ApiResponse<TaskItem>.ErrorResponse(
                "An error occurred while updating the task"));
        }
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTask(string id, [FromQuery] string category)
    {
        if (string.IsNullOrEmpty(category))
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(
                "Category is required as a query parameter"));
        }

        try
        {
            await _taskService.DeleteTaskAsync(id, category);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(
                $"Task with ID {id} not found"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting task {TaskId}", id);
            return StatusCode(500, ApiResponse<object>.ErrorResponse(
                "An error occurred while deleting the task"));
        }
    }

    [HttpGet("assigned/{assignee}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<TaskItem>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IEnumerable<TaskItem>>>> GetTasksByAssignee(
        string assignee)
    {
        try
        {
            var tasks = await _taskService.GetTasksByAssigneeAsync(assignee);
            return Ok(ApiResponse<IEnumerable<TaskItem>>.SuccessResponse(tasks));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving tasks for assignee {Assignee}", assignee);
            return StatusCode(500, ApiResponse<IEnumerable<TaskItem>>.ErrorResponse(
                "An error occurred while retrieving tasks"));
        }
    }
}