# movie.sh <person> [plan] : film_<plan> (clip unless given) into out/<person>/<person>.mp4
venv/Scripts/python -c "
import imageio_ffmpeg,subprocess,sys
subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-y','-loglevel','error','-framerate','60','-i','film_'+sys.argv[2]+'/%05d.jpg','-c:v','libx264','-crf','19','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[1]],check=True)" out/$1/$1.mp4 ${2:-clip}; ls -la out/$1/$1.mp4
