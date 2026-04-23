mergeInto(LibraryManager.library, {
    //Unity 2021_2 or before: Pointer_stringify(_src);
    //Unity 2021_2 or above: UTF8ToString(_src);
    fmmedia_free: function (ptr) { if (ptr != 0) _free(ptr); ptr = 0; },

// -------------------------> FMJPEG ------------------------->
    fmjpeg_encoder_close: function(NUM_LABEL) { if (fmjpegEncoderArray[NUM_LABEL] != null) { fmjpegEncoderArray[NUM_LABEL].Close(); fmjpegEncoderArray[NUM_LABEL] = null; }},
    fmjpeg_decoder_close: function(NUM_LABEL) { if (fmjpegDecoderArray[NUM_LABEL] != null) { fmjpegDecoderArray[NUM_LABEL].Close(); fmjpegDecoderArray[NUM_LABEL] = null; }},
    fmjpeg_encoder_encode: function (NUM_LABEL, yuvPtr, yuvSize, width, height, quality, chromaSubsampling, enableOptimize, outputPtr)
    {
        const pixelData = Module.HEAPU8.subarray(yuvPtr, yuvPtr + yuvSize);
        const outputData = fmjpegEncoderArray[NUM_LABEL].Encode(pixelData, width, height, quality, chromaSubsampling, enableOptimize);
        if (outputData == null) return 0;
        Module.HEAPU8.set(outputData, outputPtr);
        return outputData.length;
    },
    fmjpeg_decoder_getYUVSize: function(NUM_LABEL, jpegPtr, jpegSize)
    {
        const inputData = Module.HEAPU8.subarray(jpegPtr, jpegPtr + jpegSize);
        const yuvBufferSize = fmjpegDecoderArray[NUM_LABEL].GetYUVSize(inputData);
        return yuvBufferSize;
    },
    fmjpeg_decoder_decode: function(NUM_LABEL, outputPtr)
    {
        const outputData = fmjpegDecoderArray[NUM_LABEL].Decode();

        if (outputData == null) return 0;
        Module.HEAPU8.set(outputData, outputPtr);
        return outputData.length;
    },

    fmjpeg_decoder_getWidth: function(NUM_LABEL) { return fmjpegDecoderArray[NUM_LABEL].GetWidth(); },
    fmjpeg_decoder_getHeight: function(NUM_LABEL) { return fmjpegDecoderArray[NUM_LABEL].GetHeight(); },
    fmjpeg_decoder_getSubsample: function(NUM_LABEL) { return fmjpegDecoderArray[NUM_LABEL].GetSubsample(); },
// -------------------------> FMVPX ------------------------->
    fmvpx_encoder_close: function(NUM_LABEL) { if (fmvpxEncoderArray[NUM_LABEL] != null) { fmvpxEncoderArray[NUM_LABEL].Close(); fmvpxEncoderArray[NUM_LABEL] = null; } },
    fmvpx_decoder_close: function(NUM_LABEL) { if (fmvpxDecoderArray[NUM_LABEL] != null) { fmvpxDecoderArray[NUM_LABEL].Close(); fmvpxDecoderArray[NUM_LABEL] = null; } },
    fmvpx_encoder_encode: function(NUM_LABEL, yuvPtr, yuvSize, width, height, timestamp, outputPtr)
    {
        const inputData = Module.HEAPU8.subarray(yuvPtr, yuvPtr + yuvSize);
        const outputData = fmvpxEncoderArray[NUM_LABEL].Encode(inputData, width, height, timestamp);

        if (outputData == null) return 0;
        Module.HEAPU8.set(outputData, outputPtr);
        return outputData.length;
    },
    fmvpx_decoder_decode: function(NUM_LABEL, vp8Ptr, vp8Size, outputPtr)
    {
        const inputData = Module.HEAPU8.subarray(vp8Ptr, vp8Ptr + vp8Size);
        const outputData = fmvpxDecoderArray[NUM_LABEL].Decode(inputData);

        if (outputData == null) return 0;
        Module.HEAPU8.set(outputData, outputPtr);
        return outputData.length;
    },

    fmvpx_decoder_getWidth: function(NUM_LABEL) { return fmvpxDecoderArray[NUM_LABEL].GetWidth(); },
    fmvpx_decoder_getHeight: function(NUM_LABEL) { return fmvpxDecoderArray[NUM_LABEL].GetHeight(); },
    fmvpx_decoder_getSubsample: function(NUM_LABEL) { return fmvpxDecoderArray[NUM_LABEL].GetSubsample(); },
// -------------------------> FMOPUS ------------------------->
    fmopus_encoder_close: function(NUM_LABEL) { if (fmopusEncoderArray[NUM_LABEL] != null) { fmopusEncoderArray[NUM_LABEL].Close(); fmopusEncoderArray[NUM_LABEL] = null; }},
    fmopus_decoder_close: function(NUM_LABEL) { if (fmopusDecoderArray[NUM_LABEL] != null) { fmopusDecoderArray[NUM_LABEL].Close(); fmopusDecoderArray[NUM_LABEL] = null; }},
    fmopus_encoder_encode: function(NUM_LABEL, pcmPtr, pcmSize, frameSize, pcmBitDepth, outputPtr)
    {
        const inputData = Module.HEAPU8.subarray(pcmPtr, pcmPtr + pcmSize);
        const outputData = fmopusEncoderArray[NUM_LABEL].Encode(inputData, frameSize, pcmBitDepth);

        if (outputData == null) return 0;
        Module.HEAPU8.set(outputData, outputPtr);
        return outputData.length;
    },
    // fmopus_decoder_decode: function(NUM_LABEL, opusPtr, opusSize, frameSize, pcmLength, pcmBitDepth)
    // {
    //     const inputData = Module.HEAPU8.subarray(opusPtr, opusPtr + opusSize);
    //     const outputData = fmopusDecoderArray[NUM_LABEL].Decode(inputData, frameSize, pcmLength, pcmBitDepth);
    //
    //     if (outputData == null) return 0;
    //     const outputPtr = _malloc(outputData.length);
    //     Module.HEAPU8.set(outputData, outputPtr);
    //     const resultPtr = _malloc(8); // Allocate 2 ints (4 bytes each)
    //     Module.HEAP32[resultPtr / 4] = outputPtr;    // First int
    //     Module.HEAP32[resultPtr / 4 + 1] = outputData.length; // Second int
    //     return resultPtr;
    // },

    fmopus_decoder_decode: function(NUM_LABEL, opusPtr, opusSize, frameSize, pcmLength, pcmBitDepth, outputPtr)
    {
        const inputData = Module.HEAPU8.subarray(opusPtr, opusPtr + opusSize);
        const outputData = fmopusDecoderArray[NUM_LABEL].Decode(inputData, frameSize, pcmLength, pcmBitDepth);

        if (outputData == null) return 0;
        Module.HEAPU8.set(outputData, outputPtr);
        return outputData.length;
    },
//------------------------------------------
    FMAudioDecoderStreamWeb: function(NUM_LABEL, NUM_CHANNELS, NUM_SAMPLES, SAMPLE_RATE, _arrayPtr, _size)
    {
      const inputData = Module.HEAPU8.subarray(_arrayPtr, _arrayPtr + _size);
      const AUDIO_CHUNKS = new Float32Array(inputData.buffer, inputData.byteOffset, _size / Float32Array.BYTES_PER_ELEMENT);
      fmAudioDecoderArray[NUM_LABEL].Stream(NUM_CHANNELS, NUM_SAMPLES, SAMPLE_RATE, AUDIO_CHUNKS);
    },
    FMStopMicStream: function()
    {
      if (MicRecorder != null) MicRecorder.disconnect();
      MicRecording = false;
    },
    FMCaptureMicStart_2021_2: function(_callbackID, _callback)
    {
        console.log("JS: FMCaptureMicStart");
        if (MicRecording == false) MicRecording = true;

        function FMCaptureMicStream(audioStream)
        {
          const micAudioContext = new AudioContext();
          const sampleRate = micAudioContext.sampleRate;
          const volume = micAudioContext.createGain(); //creates a gain node
          const audioInput = micAudioContext.createMediaStreamSource(audioStream); //creates an audio node from the microphone incoming stream
          audioInput.connect(volume);

          const bufferSize = 2048;
          const recorder = (micAudioContext.createScriptProcessor ||  micAudioContext.createJavaScriptNode).call(micAudioContext, bufferSize, 1, 1);
          MicRecorder = recorder;

          recorder.onaudioprocess = function(event)
          {
             const samples = event.inputBuffer.getChannelData(0);
             const PCM32Samples = OutputSampleRate < sampleRate ? downsampleAudioPCMArray(samples, sampleRate, OutputSampleRate) : samples;
             const outputLength = PCM32Samples.length * Float32Array.BYTES_PER_ELEMENT;
             const outputPtr = _malloc(outputLength);
             Module.HEAPU8.set(new Uint8Array(PCM32Samples.buffer), outputPtr);
             Module.dynCall_viii(_callback, _callbackID, outputLength, outputPtr);
          };
          volume.connect(recorder); //connect recorder
          recorder.connect(micAudioContext.destination); //start recording
        }

        navigator.getUserMedia = navigator.getUserMedia ||  navigator.webkitGetUserMedia ||  navigator.mozGetUserMedia ||  navigator.msGetUserMedia;
        if (navigator.mediaDevices)
        {
            navigator.mediaDevices.getUserMedia({ audio: true})
            .then((stream) => {
              /* use the stream */
                    console.log("JS: mediaDevices exist stream!");
              FMCaptureMicStream(stream); console.log("mediaDevices exist stream!");
            })
            .catch((err) => {
              /* handle the error */
              console.log('Error capturing audio.');
            });
        }
        else
        {
            if (navigator.getUserMedia)
            {
               //navigator.getUserMedia({ audio: true}, function(stream){ FMCaptureMicStream(stream); }, function(error){ console.log('Error capturing audio.'); } );
            } else { console.log('getUserMedia not supported in this browser.'); }
        }

        //ref: https://stackoverflow.com/questions/52787510
        function downsampleAudioPCMArray(buffer, fromSampleRate, toSampleRate)
        {
           // buffer is a Float32Array
           var sampleRateRatio = Math.round(fromSampleRate / toSampleRate);
           var newLength = Math.round(buffer.length / sampleRateRatio);

           var result = new Float32Array(newLength);
           var offsetResult = 0;
           var offsetBuffer = 0;
           while (offsetResult < result.length)
           {
               var nextOffsetBuffer = Math.round((offsetResult + 1) * sampleRateRatio);
               var accum = 0, count = 0;
               for (var i = offsetBuffer; i < nextOffsetBuffer && i < buffer.length; i++)
               {
                   accum += buffer[i];
                   count++;
               }
               result[offsetResult] = accum / count;
               offsetResult++;
               offsetBuffer = nextOffsetBuffer;
           }
           return result;
        }
    },
    //----------------------NOT USE???---------------
    FMBlockOpenGLPipeline: function ()
    {
        var gl = Module.ctx; // Get the WebGL context
        var buffer = new Uint8Array(4); // Small buffer for 1 pixel (RGBA)
        // Read 1 pixel from the top-left corner of the framebuffer
        gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, buffer);
    },

    FMReadRenderTexturePixels: function(texturePtr, width, height, channelCount)
    {
        const gl = Module.ctx;

        // Retrieve the WebGL texture using the pointer
        const texture = GL.textures[texturePtr];
        if (!texture)
        {
            console.error("Invalid texture pointer:", texturePtr);
            return 0;
        }

        // Bind the texture to a framebuffer
        const framebuffer = gl.createFramebuffer();
        gl.bindFramebuffer(gl.FRAMEBUFFER, framebuffer);
        gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, texture, 0);

        // Check framebuffer status
        const status = gl.checkFramebufferStatus(gl.FRAMEBUFFER);
        if (status !== gl.FRAMEBUFFER_COMPLETE)
        {
            console.error("Framebuffer incomplete:", status);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null);
            gl.deleteFramebuffer(framebuffer);
            return 0;
        }

        // Allocate a buffer for the R8 data if channelCount is 1, RGB24 if channelCount is 3
        const pixelData = new Uint8Array(width * height * channelCount);
        gl.readPixels(0, 0, width, height, gl.RED, gl.UNSIGNED_BYTE, pixelData);

        // Cleanup
        gl.bindFramebuffer(gl.FRAMEBUFFER, null);
        gl.deleteFramebuffer(framebuffer);

        // Allocate memory in Unity's HEAP and copy the pixel data
        const bufferPtr = _malloc(pixelData.length);
        if (!bufferPtr)
        {
            console.error("Failed to allocate memory in HEAP.");
            return 0;
        }

        Module.HEAPU8.set(pixelData, bufferPtr);
        return bufferPtr; // Return pointer to the allocated memory
    },
});
