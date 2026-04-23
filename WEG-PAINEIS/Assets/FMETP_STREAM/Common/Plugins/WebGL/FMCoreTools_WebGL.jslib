mergeInto(LibraryManager.library, {
    //Unity 2021_2 or before: Pointer_stringify(_src);
    //Unity 2021_2 or above: UTF8ToString(_src);

    FMCoreTools_malloc: function (size) { return _malloc(size); },
    FMCoreTools_free: function (ptr) { if (ptr != 0) _free(ptr); ptr = 0; },

    FMCoreTools_isModuleDefined: function(inputString)
    {
        var moduleName = UTF8ToString(inputString);
        // if (typeof window[moduleName] == 'undefined') return false;
        // if (window[moduleName] === null) return false;
        // return true;

        if (!(moduleName in ModuleReadyMap)) return false;
        if (ModuleReadyMap[moduleName] == 'undefined') return false;
        if (ModuleReadyMap[moduleName]) return true;
        return false;
    },
    FMCoreTools_WebGLAddScript_2021_2: function (_innerHTML, _src, _id, _onload)
    {
      var script = UTF8ToString(_innerHTML);
      var src = UTF8ToString(_src);
      var id = UTF8ToString(_id);
      var onload = UTF8ToString(_onload);
      var scriptElement = document.createElement("script");
      scriptElement.innerHTML = script;
      if (src.length > 0) scriptElement.setAttribute("src", src);
      if (id.length > 0) scriptElement.setAttribute("id", id);
      if (onload.length > 0) scriptElement.setAttribute("onload", onload);
      document.head.appendChild(scriptElement);
    },

    FMCoreTools_WebGLRemoveScriptById: function (_id)
    {
        var id = UTF8ToString(_id); // Convert the C# string to JavaScript string
        var scriptElement = document.getElementById(id); // Find the script by ID
        if (scriptElement)
        {
            scriptElement.remove(); // Remove the script from the DOM
            console.log("Script with id '" + id + "' removed successfully.");
        }
        else
        {
            console.warn("Script with id '" + id + "' not found.");
        }
    },

});
