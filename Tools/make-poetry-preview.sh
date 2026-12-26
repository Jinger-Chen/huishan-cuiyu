#!/bin/bash
# Keep the original scene 07 command working.
exec /bin/bash "$(dirname "$0")/make-scene-preview.sh" "$1" poetry
