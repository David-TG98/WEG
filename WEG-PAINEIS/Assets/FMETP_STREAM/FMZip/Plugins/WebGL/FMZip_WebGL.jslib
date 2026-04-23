mergeInto(LibraryManager.library, {
  //Unity 2021_2 or before: Pointer_stringify(_src);
  //Unity 2021_2 or above: UTF8ToString(_src);
  fmzip_gzip_compress: function(inputPtr, inputSize, compressionLevel)
  {
    const inputData = Module.HEAPU8.subarray(inputPtr, inputPtr + inputSize);
    const outputData = FMZip.compress(inputData, compressionLevel);

    if (outputData == null) return 0;
    const outputPtr = _malloc(outputData.length);
    Module.HEAPU8.set(outputData, outputPtr);
    const resultPtr = _malloc(8); // Allocate 2 ints (4 bytes each)
    Module.HEAP32[resultPtr / 4] = outputPtr;    // First int
    Module.HEAP32[resultPtr / 4 + 1] = outputData.length; // Second int
    return resultPtr;
  },

  fmzip_gzip_decompress: function(inputPtr, inputSize)
  {
    const inputData = Module.HEAPU8.subarray(inputPtr, inputPtr + inputSize);
    const outputData = FMZip.decompress(inputData);

    if (outputData == null) return 0;
    const outputPtr = _malloc(outputData.length);
    Module.HEAPU8.set(outputData, outputPtr);
    const resultPtr = _malloc(8); // Allocate 2 ints (4 bytes each)
    Module.HEAP32[resultPtr / 4] = outputPtr;    // First int
    Module.HEAP32[resultPtr / 4 + 1] = outputData.length; // Second int
    return resultPtr;
  },

    FMUnzipBytesJSAsync: function(_array, _size, _callbackID, _callback)
    {
      const newArray = new ArrayBuffer(_size);
      const newByteArray = new Uint8Array(newArray);
      for(var i = 0; i < _size; i++) newByteArray[i] = HEAPU8[_array + i];

      var gunzip = new Zlib.Gunzip (newByteArray);
      var bytes = gunzip.decompress();

      var outputLength = bytes.length;
      var outputPtr = _malloc(outputLength);
      Module.HEAPU8.set(bytes, outputPtr);
      Module.dynCall_viii(_callback, _callbackID, outputLength, outputPtr);
    },

    fmzip_free: function (ptr) { _free(ptr); },
    FMUnzipBytesJS: function(zipPtr, zipSize)
    {
      const zipData = Module.HEAPU8.subarray(zipPtr, zipPtr + zipSize);
      var gunzip = new Zlib.Gunzip (zipData);
      var outputData = gunzip.decompress();

      if (outputData == null) return 0;
      const outputPtr = _malloc(outputData.length);
      Module.HEAPU8.set(outputData, outputPtr);
      const result = [outputPtr, outputData.length];
      const resultPtr = _malloc(length * 4);
      Module.HEAP32.set(result, resultPtr / 4);
      gunzip = null; // free it...
      return resultPtr;
    },
});
